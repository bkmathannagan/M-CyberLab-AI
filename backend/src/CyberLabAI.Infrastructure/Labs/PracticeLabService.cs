using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Labs.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Labs;

public sealed partial class PracticeLabService(
    CyberLabDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IPracticeLabService
{
    public async Task<ServiceResult<IReadOnlyCollection<PracticeLabListItemDto>>> GetLabsAsync(
        Guid userId,
        string? difficulty,
        bool includeUnpublished,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.PracticeLabs
            .AsNoTracking()
            .Include(l => l.Tasks)
            .AsQueryable();

        if (!includeUnpublished)
        {
            query = query.Where(l => l.IsPublished);
        }

        if (!string.IsNullOrWhiteSpace(difficulty))
        {
            var diff = difficulty.Trim();
            query = query.Where(l => l.Difficulty == diff);
        }

        var labs = await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var labIds = labs.Select(l => l.Id).ToArray();
        var sessions = await dbContext.LabSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && labIds.Contains(s.PracticeLabId))
            .ToDictionaryAsync(s => s.PracticeLabId, cancellationToken);

        var items = labs.Select(lab =>
        {
            var session = sessions.GetValueOrDefault(lab.Id);
            var completedIds = ParseCompletedTaskIds(session?.CompletedTaskIdsJson);
            var totalTasks = lab.Tasks.Count;
            var completedCount = lab.Tasks.Count(t => completedIds.Contains(t.Id));
            var pct = totalTasks > 0 ? (int)Math.Round(completedCount * 100.0 / totalTasks) : 0;

            return new PracticeLabListItemDto(
                lab.Id,
                lab.CourseId,
                lab.Title,
                lab.Slug,
                lab.Summary,
                lab.Category,
                lab.Difficulty,
                lab.EstimatedMinutes,
                totalTasks,
                lab.Tasks.Sum(t => t.Points),
                session is not null,
                session?.IsCompleted ?? false,
                completedCount,
                pct);
        }).ToArray();

        return ServiceResult<IReadOnlyCollection<PracticeLabListItemDto>>.Success(items);
    }

    public async Task<ServiceResult<PracticeLabDetailDto>> GetByIdAsync(
        Guid labId,
        Guid userId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var lab = await dbContext.PracticeLabs
            .AsNoTracking()
            .Include(l => l.Tasks)
            .FirstOrDefaultAsync(l => l.Id == labId, cancellationToken);

        if (lab is null || (!lab.IsPublished && !isStaff))
        {
            return ServiceResult<PracticeLabDetailDto>.Failure(404, "lab_not_found", "Practice lab could not be found.");
        }

        var session = await dbContext.LabSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.PracticeLabId == labId && s.UserId == userId, cancellationToken);

        return ServiceResult<PracticeLabDetailDto>.Success(MapDetail(lab, session));
    }

    public async Task<ServiceResult<PracticeLabDetailDto>> CreateLabAsync(
        Guid instructorId,
        CreatePracticeLabRequest request,
        CancellationToken cancellationToken = default)
    {
        var baseSlug = GenerateSlug(request.Title);
        var slug = baseSlug;
        var suffix = 2;
        while (await dbContext.PracticeLabs.AnyAsync(l => l.Slug == slug, cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var lab = new PracticeLab
        {
            CourseId = request.CourseId,
            Title = request.Title.Trim(),
            Slug = slug,
            Summary = request.Summary.Trim(),
            ScenarioMarkdown = request.ScenarioMarkdown.Trim(),
            Category = request.Category.Trim(),
            Difficulty = request.Difficulty.Trim(),
            EstimatedMinutes = request.EstimatedMinutes,
            IsPublished = request.IsPublished,
            InstructorId = instructorId,
            Tasks = request.Tasks.Select((t, idx) => new LabTask
            {
                Title = t.Title.Trim(),
                Instructions = t.Instructions.Trim(),
                Hint = t.Hint?.Trim(),
                RequiresFlag = t.RequiresFlag,
                ExpectedFlagHash = t.RequiresFlag && !string.IsNullOrWhiteSpace(t.ExpectedFlag)
                    ? ComputeFlagHash(t.ExpectedFlag)
                    : null,
                Points = t.Points,
                OrderIndex = t.OrderIndex > 0 ? t.OrderIndex : idx + 1
            }).ToList()
        };

        dbContext.PracticeLabs.Add(lab);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<PracticeLabDetailDto>.Success(MapDetail(lab, null), statusCode: 201);
    }

    public async Task<ServiceResult<PracticeLabDetailDto>> StartSessionAsync(
        Guid labId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var lab = await dbContext.PracticeLabs
            .AsNoTracking()
            .Include(l => l.Tasks)
            .FirstOrDefaultAsync(l => l.Id == labId && l.IsPublished, cancellationToken);

        if (lab is null)
        {
            return ServiceResult<PracticeLabDetailDto>.Failure(404, "lab_not_found", "Published practice lab could not be found.");
        }

        var session = await dbContext.LabSessions
            .FirstOrDefaultAsync(s => s.PracticeLabId == labId && s.UserId == userId, cancellationToken);

        if (session is null)
        {
            session = new LabSession
            {
                PracticeLabId = labId,
                UserId = userId,
                StartedAtUtc = dateTimeProvider.UtcNow,
                CompletedTaskIdsJson = "[]"
            };
            dbContext.LabSessions.Add(session);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<PracticeLabDetailDto>.Success(MapDetail(lab, session), statusCode: 201);
        }

        return ServiceResult<PracticeLabDetailDto>.Success(MapDetail(lab, session));
    }

    public async Task<ServiceResult<LabTaskCompletionResultDto>> CompleteTaskAsync(
        Guid labId,
        Guid taskId,
        Guid userId,
        CompleteLabTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var lab = await dbContext.PracticeLabs
            .AsNoTracking()
            .Include(l => l.Tasks)
            .FirstOrDefaultAsync(l => l.Id == labId && l.IsPublished, cancellationToken);

        if (lab is null)
        {
            return ServiceResult<LabTaskCompletionResultDto>.Failure(404, "lab_not_found", "Practice lab could not be found.");
        }

        var task = lab.Tasks.FirstOrDefault(t => t.Id == taskId);
        if (task is null)
        {
            return ServiceResult<LabTaskCompletionResultDto>.Failure(404, "task_not_found", "Lab task could not be found.");
        }

        if (task.RequiresFlag)
        {
            if (string.IsNullOrWhiteSpace(request.Flag) || string.IsNullOrWhiteSpace(task.ExpectedFlagHash))
            {
                return ServiceResult<LabTaskCompletionResultDto>.Failure(400, "invalid_flag", "Incorrect or missing flag.");
            }

            var submittedHash = ComputeFlagHash(request.Flag);
            if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(submittedHash),
                Encoding.UTF8.GetBytes(task.ExpectedFlagHash)))
            {
                return ServiceResult<LabTaskCompletionResultDto>.Failure(400, "invalid_flag", "Submitted flag is incorrect. Check the hint and try again.");
            }
        }

        var utcNow = dateTimeProvider.UtcNow;
        var session = await dbContext.LabSessions
            .FirstOrDefaultAsync(s => s.PracticeLabId == labId && s.UserId == userId, cancellationToken);

        if (session is null)
        {
            session = new LabSession
            {
                PracticeLabId = labId,
                UserId = userId,
                StartedAtUtc = utcNow,
                CompletedTaskIdsJson = "[]"
            };
            dbContext.LabSessions.Add(session);
        }

        var completedIds = ParseCompletedTaskIds(session.CompletedTaskIdsJson);
        completedIds.Add(task.Id);

        var validTaskIds = lab.Tasks.Select(t => t.Id).ToHashSet();
        completedIds.IntersectWith(validTaskIds);

        session.CompletedTaskIdsJson = JsonSerializer.Serialize(completedIds.ToArray());
        session.EarnedPoints = lab.Tasks.Where(t => completedIds.Contains(t.Id)).Sum(t => t.Points);

        var totalTasks = lab.Tasks.Count;
        var totalPoints = lab.Tasks.Sum(t => t.Points);
        var labCompleted = totalTasks > 0 && completedIds.Count >= totalTasks;
        session.IsCompleted = labCompleted;
        if (labCompleted && !session.CompletedAtUtc.HasValue)
        {
            session.CompletedAtUtc = utcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var pct = totalTasks > 0 ? (int)Math.Round(completedIds.Count * 100.0 / totalTasks) : 0;

        return ServiceResult<LabTaskCompletionResultDto>.Success(
            new LabTaskCompletionResultDto(
                lab.Id,
                task.Id,
                true,
                labCompleted,
                completedIds.Count,
                totalTasks,
                session.EarnedPoints,
                totalPoints,
                pct));
    }

    public static string ComputeFlagHash(string rawFlag)
    {
        var normalized = rawFlag.Trim();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }

    private static HashSet<Guid> ParseCompletedTaskIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            var list = JsonSerializer.Deserialize<Guid[]>(json);
            return list is null ? [] : list.ToHashSet();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static PracticeLabDetailDto MapDetail(PracticeLab lab, LabSession? session)
    {
        var completedIds = ParseCompletedTaskIds(session?.CompletedTaskIdsJson);
        var orderedTasks = lab.Tasks
            .OrderBy(t => t.OrderIndex)
            .Select(t => new LabTaskDto(
                t.Id,
                t.OrderIndex,
                t.Title,
                t.Instructions,
                t.Hint,
                t.RequiresFlag,
                t.Points,
                completedIds.Contains(t.Id)))
            .ToArray();

        var totalTasks = orderedTasks.Length;
        var completedCount = orderedTasks.Count(t => t.IsCompleted);
        var totalPoints = orderedTasks.Sum(t => t.Points);
        var earnedPoints = orderedTasks.Where(t => t.IsCompleted).Sum(t => t.Points);
        var pct = totalTasks > 0 ? (int)Math.Round(completedCount * 100.0 / totalTasks) : 0;

        return new PracticeLabDetailDto(
            lab.Id,
            lab.CourseId,
            lab.Title,
            lab.Slug,
            lab.Summary,
            lab.ScenarioMarkdown,
            lab.Category,
            lab.Difficulty,
            lab.EstimatedMinutes,
            session is not null,
            session?.IsCompleted ?? false,
            session?.StartedAtUtc,
            session?.CompletedAtUtc,
            earnedPoints,
            totalPoints,
            completedCount,
            totalTasks,
            pct,
            orderedTasks);
    }

    private static string GenerateSlug(string title)
    {
        var cleaned = SlugNonAlnumRegex().Replace(title.Trim().ToLowerInvariant(), "-").Trim('-');
        return string.IsNullOrWhiteSpace(cleaned) ? $"lab-{Guid.NewGuid():N}"[..16] : cleaned;
    }

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.Compiled)]
    private static partial Regex SlugNonAlnumRegex();
}
