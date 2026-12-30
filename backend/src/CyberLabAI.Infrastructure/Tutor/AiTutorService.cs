using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Tutor.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberLabAI.Infrastructure.Tutor;

public sealed partial class AiTutorService(
    CyberLabDbContext dbContext,
    IDateTimeProvider dateTime,
    IOptions<AiTutorOptions> tutorOptions,
    IHttpClientFactory httpClientFactory,
    ILogger<AiTutorService> logger) : IAiTutorService
{
    private static readonly string[] DisallowedAttackTerms =
    [
        "ransomware payload",
        "write malware",
        "exploit real",
        "ddos attack script",
        "steal passwords from",
        "hack my neighbor",
        "bypass bank"
    ];

    public async Task<IReadOnlyCollection<TutorConversationListItemDto>> GetConversationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TutorConversations
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.LastMessageAtUtc)
            .Select(c => new TutorConversationListItemDto(
                c.Id,
                c.Title,
                c.Topic,
                c.CourseId,
                c.PracticeLabId,
                c.Messages.Count,
                c.LastMessageAtUtc,
                c.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<TutorConversationDetailDto>> GetConversationByIdAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.TutorConversations
            .AsNoTracking()
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken);

        if (conversation is null)
        {
            return ServiceResult<TutorConversationDetailDto>.Failure(404, "tutor.not_found", "Conversation not found.");
        }

        return ServiceResult<TutorConversationDetailDto>.Success(MapDetail(conversation));
    }

    public async Task<ServiceResult<TutorConversationDetailDto>> CreateConversationAsync(
        Guid userId,
        CreateTutorConversationRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = dateTime.UtcNow;
        var topic = string.IsNullOrWhiteSpace(request.Topic) ? "General" : request.Topic.Trim();
        var title = !string.IsNullOrWhiteSpace(request.Title)
            ? request.Title.Trim()
            : !string.IsNullOrWhiteSpace(request.InitialPrompt)
                ? BuildTitleFromPrompt(request.InitialPrompt)
                : $"{topic} Coaching Session";

        var conversation = new TutorConversation
        {
            UserId = userId,
            Title = title,
            Topic = topic,
            CourseId = request.CourseId,
            PracticeLabId = request.PracticeLabId,
            LastMessageAtUtc = now
        };

        dbContext.TutorConversations.Add(conversation);

        if (!string.IsNullOrWhiteSpace(request.InitialPrompt))
        {
            var prompt = request.InitialPrompt.Trim();
            var userMsg = new TutorMessage
            {
                ConversationId = conversation.Id,
                Role = "user",
                Content = prompt,
                ModelUsed = "user-input",
                SentAtUtc = now
            };
            conversation.Messages.Add(userMsg);

            var (replyText, modelUsed) = await GenerateAssistantReplyAsync(
                userId,
                conversation,
                prompt,
                cancellationToken);

            var assistantMsg = new TutorMessage
            {
                ConversationId = conversation.Id,
                Role = "assistant",
                Content = replyText,
                ModelUsed = modelUsed,
                SentAtUtc = dateTime.UtcNow
            };
            conversation.Messages.Add(assistantMsg);
            conversation.LastMessageAtUtc = assistantMsg.SentAtUtc;
        }
        else
        {
            var welcomeMsg = new TutorMessage
            {
                ConversationId = conversation.Id,
                Role = "assistant",
                Content =
                    $"Welcome to **CyberLab AI Tutor** ({topic}). Ask me about defensive architecture, " +
                    "OWASP Top 10, network segmentation, JWT/CSRF hardening, or request a guided hint for your active Practice Labs.",
                ModelUsed = "cyberlab-mentor-v1",
                SentAtUtc = now
            };
            conversation.Messages.Add(welcomeMsg);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<TutorConversationDetailDto>.Success(MapDetail(conversation), 201);
    }

    public async Task<ServiceResult<SendTutorMessageResponse>> SendMessageAsync(
        Guid conversationId,
        Guid userId,
        SendTutorMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.TutorConversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken);

        if (conversation is null)
        {
            return ServiceResult<SendTutorMessageResponse>.Failure(404, "tutor.not_found", "Conversation not found.");
        }

        var prompt = request.Content.Trim();
        var now = dateTime.UtcNow;

        var userMsg = new TutorMessage
        {
            ConversationId = conversation.Id,
            Role = "user",
            Content = prompt,
            ModelUsed = "user-input",
            SentAtUtc = now
        };
        dbContext.TutorMessages.Add(userMsg);

        var (replyText, modelUsed) = await GenerateAssistantReplyAsync(
            userId,
            conversation,
            prompt,
            cancellationToken);

        var assistantMsg = new TutorMessage
        {
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = replyText,
            ModelUsed = modelUsed,
            SentAtUtc = dateTime.UtcNow
        };
        dbContext.TutorMessages.Add(assistantMsg);

        conversation.LastMessageAtUtc = assistantMsg.SentAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<SendTutorMessageResponse>.Success(
            new SendTutorMessageResponse(
                conversation.Id,
                MapMessage(userMsg),
                MapMessage(assistantMsg)));
    }

    public async Task<ServiceResult<bool>> DeleteConversationAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.TutorConversations
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken);

        if (conversation is null)
        {
            return ServiceResult<bool>.Failure(404, "tutor.not_found", "Conversation not found.");
        }

        dbContext.TutorConversations.Remove(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(true, 204);
    }

    private async Task<(string Reply, string ModelUsed)> GenerateAssistantReplyAsync(
        Guid userId,
        TutorConversation conversation,
        string userPrompt,
        CancellationToken cancellationToken)
    {
        var lower = userPrompt.ToLowerInvariant();

        if (DisallowedAttackTerms.Any(lower.Contains))
        {
            return (
                "I cannot assist with unauthorized attacks, malware creation, or exploiting real-world targets. " +
                "I can, however, explain how defenders detect and mitigate this threat class, review secure architecture " +
                "patterns, or walk through authorized CyberLab AI practice scenarios.",
                "cyberlab-safety-guard");
        }

        var enrolledTitles = await dbContext.CourseEnrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .Select(e => e.Course.Title)
            .Take(3)
            .ToListAsync(cancellationToken);

        var activeLabTitle = conversation.PracticeLabId.HasValue
            ? await dbContext.PracticeLabs
                .AsNoTracking()
                .Where(l => l.Id == conversation.PracticeLabId.Value)
                .Select(l => l.Title)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var opts = tutorOptions.Value;
        if (!string.IsNullOrWhiteSpace(opts.Endpoint) && !string.IsNullOrWhiteSpace(opts.ApiKey))
        {
            var externalReply = await TryCallExternalLlmAsync(
                opts,
                conversation,
                userPrompt,
                enrolledTitles,
                activeLabTitle,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(externalReply))
            {
                return (externalReply, opts.Model);
            }
        }

        return (BuildMentorResponse(userPrompt, conversation.Topic, enrolledTitles, activeLabTitle), "cyberlab-mentor-v1");
    }

    private async Task<string?> TryCallExternalLlmAsync(
        AiTutorOptions opts,
        TutorConversation conversation,
        string userPrompt,
        List<string> enrolledTitles,
        string? activeLabTitle,
        CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("AiTutor");
            using var req = new HttpRequestMessage(HttpMethod.Post, opts.Endpoint);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", opts.ApiKey);

            var systemPrompt =
                "You are CyberLab AI Tutor, a defensive cybersecurity mentor. " +
                "Give concise, accurate, actionable guidance with OWASP/NIST references. " +
                "Never provide live exploit payloads against unauthorized targets, and never reveal lab flags or quiz answer keys. " +
                $"Topic: {conversation.Topic}. " +
                (enrolledTitles.Count > 0 ? $"Learner enrolled courses: {string.Join(", ", enrolledTitles)}. " : string.Empty) +
                (activeLabTitle is not null ? $"Active practice lab: {activeLabTitle}." : string.Empty);

            var history = conversation.Messages
                .OrderBy(m => m.SentAtUtc)
                .TakeLast(6)
                .Select(m => new { role = m.Role, content = m.Content })
                .ToList();

            var messages = new List<object> { new { role = "system", content = systemPrompt } };
            messages.AddRange(history);
            messages.Add(new { role = "user", content = userPrompt });

            req.Content = JsonContent.Create(new
            {
                model = opts.Model,
                messages,
                temperature = 0.3
            });

            using var resp = await client.SendAsync(req, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                LogExternalStatusFailure((int)resp.StatusCode);
                return null;
            }

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            if (doc.RootElement.TryGetProperty("choices", out var choices) &&
                choices.GetArrayLength() > 0 &&
                choices[0].TryGetProperty("message", out var msg) &&
                msg.TryGetProperty("content", out var content))
            {
                return content.GetString()?.Trim();
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            LogExternalRequestException(ex);
        }

        return null;
    }

    private static string BuildMentorResponse(
        string prompt,
        string topic,
        List<string> enrolledTitles,
        string? activeLabTitle)
    {
        var lower = prompt.ToLowerInvariant();
        var sb = new StringBuilder();

        if (lower.Contains("sql") || lower.Contains("injection") || lower.Contains("sqli"))
        {
            sb.AppendLine("### SQL Injection (OWASP A03: Injection)");
            sb.AppendLine("- **Root Cause**: Untrusted input concatenated directly into SQL statements alters query structure.");
            sb.AppendLine("- **Primary Defense**: Always use parameterized queries / prepared statements (e.g., EF Core LINQ or `SqlParameter`).");
            sb.AppendLine("- **Defense in Depth**: Enforce least-privilege DB accounts, strict input allow-lists, and never leak raw SQL stack traces.");
        }
        else if (lower.Contains("xss") || lower.Contains("cookie") || lower.Contains("csrf") || lower.Contains("jwt") || lower.Contains("token"))
        {
            sb.AppendLine("### Web Session, JWT & Cookie Hardening");
            sb.AppendLine("- **Refresh Token Storage**: Store browser refresh tokens in `HttpOnly; Secure; SameSite=Strict` cookies (never `localStorage`) to protect against XSS token theft.");
            sb.AppendLine("- **CSRF Protection**: Pair cookie-based refresh/logout endpoints with double-submit `X-CSRF-TOKEN` validation.");
            sb.AppendLine("- **Rotation & Reuse Detection**: Rotate refresh tokens on every refresh and revoke the entire token family if a previously rotated token is replayed.");
        }
        else if (lower.Contains("firewall") || lower.Contains("acl") || lower.Contains("port") || lower.Contains("network") || lower.Contains("ssh"))
        {
            sb.AppendLine("### Network Segmentation & Firewall Hardening");
            sb.AppendLine("- **Zero-Trust Baseline**: Start with an explicit **deny-by-default** ingress/egress policy.");
            sb.AppendLine("- **Least Exposure**: Never expose administrative ports (`22/SSH`, `1433/SQL`, `3389/RDP`) directly to `0.0.0.0/0`; restrict to bastion/VPN CIDR ranges.");
            sb.AppendLine("- **Verification**: Validate open sockets and ACL rule order top-down so specific allow rules precede the final catch-all deny rule.");
        }
        else if (lower.Contains("iam") || lower.Contains("rbac") || lower.Contains("role") || lower.Contains("privilege"))
        {
            sb.AppendLine("### Identity, RBAC & Least Privilege");
            sb.AppendLine("- **Separation of Duties**: Restrict administrative actions to `Admin`/`SuperAdmin` policies and protect `SuperAdmin` escalation paths.");
            sb.AppendLine("- **Immediate Revocation**: When deactivating an account, immediately revoke active refresh tokens and check account status during JWT validation.");
            sb.AppendLine("- **Auditability**: Record actor, target, action, and UTC timestamp in an immutable audit log for every privilege change.");
        }
        else if (lower.Contains("flag") || lower.Contains("answer"))
        {
            sb.AppendLine("### Guided Learning Policy");
            sb.AppendLine("I won't give away the exact lab flag or quiz answer key directly—let's solve it step-by-step instead:");
            sb.AppendLine("1. Re-read the lab scenario and identify the specific misconfiguration or security control.");
            sb.AppendLine("2. Check the built-in task hint if you're stuck on the format.");
            sb.AppendLine("3. Share what you've checked so far and I'll guide you to the right defensive principle.");
        }
        else
        {
            sb.AppendLine($"### CyberLab AI Mentor — {topic}");
            sb.AppendLine("Here is a structured defensive approach to your question:");
            sb.AppendLine("1. **Identify the Asset & Threat**: Clarify what data, identity, or service is exposed and what attacker capability applies (STRIDE).");
            sb.AppendLine("2. **Apply Preventive Controls**: Enforce authentication, least-privilege authorization, input validation, and encryption in transit/at rest.");
            sb.AppendLine("3. **Verify & Monitor**: Add automated integration tests for negative security paths (401/403/400) and log security-relevant events.");
        }

        if (activeLabTitle is not null)
        {
            sb.AppendLine();
            sb.AppendLine($"**Active Lab Context**: `{activeLabTitle}` — focus on verifying each objective's security control before submitting.");
        }
        else if (enrolledTitles.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine($"**Your Enrolled Track**: {string.Join(", ", enrolledTitles)}.");
        }

        return sb.ToString().Trim();
    }

    private static string BuildTitleFromPrompt(string prompt)
    {
        var clean = prompt.Trim().ReplaceLineEndings(" ");
        return clean.Length <= 70 ? clean : $"{clean[..67]}...";
    }

    private static TutorConversationDetailDto MapDetail(TutorConversation conversation) =>
        new(
            conversation.Id,
            conversation.Title,
            conversation.Topic,
            conversation.CourseId,
            conversation.PracticeLabId,
            conversation.LastMessageAtUtc,
            conversation.Messages
                .OrderBy(m => m.SentAtUtc)
                .Select(MapMessage)
                .ToList());

    private static TutorMessageDto MapMessage(TutorMessage m) =>
        new(m.Id, m.Role, m.Content, m.ModelUsed, m.SentAtUtc);

    [LoggerMessage(Level = LogLevel.Warning, Message = "External AI Tutor endpoint returned HTTP {StatusCode}; falling back to built-in mentor.")]
    private partial void LogExternalStatusFailure(int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "External AI Tutor request failed; falling back to built-in mentor.")]
    private partial void LogExternalRequestException(Exception ex);
}
