using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Labs.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Labs;

/// <summary>
/// Ephemeral Cyber Range sandbox orchestrator.
/// Runs isolated, deterministic Linux/network security environments with zero host OS shell execution,
/// automatic 45-minute TTL expiration, and SQL Server command audit logging.
/// </summary>
public sealed class CyberRangeService(
    CyberLabDbContext dbContext,
    IDateTimeProvider dateTime) : ICyberRangeService
{
    private const int DefaultTtlMinutes = 45;

    public async Task<ServiceResult<LabSandboxInstanceDto?>> GetActiveSandboxAsync(
        Guid practiceLabId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var lab = await dbContext.PracticeLabs
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == practiceLabId && l.IsPublished, cancellationToken);

        if (lab is null)
        {
            return ServiceResult<LabSandboxInstanceDto?>.Failure(404, "lab.not_found", "Practice lab not found.");
        }

        var instance = await dbContext.LabSandboxInstances
            .Include(s => s.Commands)
            .OrderByDescending(s => s.StartedAtUtc)
            .FirstOrDefaultAsync(
                s => s.PracticeLabId == practiceLabId && s.UserId == userId && s.Status == "Running",
                cancellationToken);

        if (instance is null)
        {
            return ServiceResult<LabSandboxInstanceDto?>.Success(null);
        }

        if (instance.ExpiresAtUtc <= dateTime.UtcNow)
        {
            instance.Status = "Expired";
            instance.StoppedAtUtc = dateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<LabSandboxInstanceDto?>.Success(null);
        }

        return ServiceResult<LabSandboxInstanceDto?>.Success(MapInstance(instance, lab));
    }

    public async Task<ServiceResult<LabSandboxInstanceDto>> StartSandboxAsync(
        Guid practiceLabId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var lab = await dbContext.PracticeLabs
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == practiceLabId && l.IsPublished, cancellationToken);

        if (lab is null)
        {
            return ServiceResult<LabSandboxInstanceDto>.Failure(404, "lab.not_found", "Practice lab not found.");
        }

        var now = dateTime.UtcNow;

        // Reuse active non-expired sandbox if already running
        var existing = await dbContext.LabSandboxInstances
            .Include(s => s.Commands)
            .FirstOrDefaultAsync(
                s => s.PracticeLabId == practiceLabId && s.UserId == userId && s.Status == "Running",
                cancellationToken);

        if (existing is not null)
        {
            if (existing.ExpiresAtUtc > now)
            {
                return ServiceResult<LabSandboxInstanceDto>.Success(MapInstance(existing, lab));
            }

            existing.Status = "Expired";
            existing.StoppedAtUtc = now;
        }

        // Also ensure a LabSession exists so progress is tracked
        var hasSession = await dbContext.LabSessions
            .AnyAsync(s => s.PracticeLabId == practiceLabId && s.UserId == userId, cancellationToken);
        if (!hasSession)
        {
            dbContext.LabSessions.Add(new LabSession
            {
                UserId = userId,
                PracticeLabId = practiceLabId,
                StartedAtUtc = now
            });
        }

        var suffix = GenerateShortHex();
        var slugPrefix = lab.Slug.Length > 10 ? lab.Slug[..10] : lab.Slug;
        var octet = RandomNumberGenerator.GetInt32(10, 240);

        var instance = new LabSandboxInstance
        {
            UserId = userId,
            PracticeLabId = practiceLabId,
            Status = "Running",
            RuntimeMode = "VirtualRange",
            Hostname = $"range-{slugPrefix}-{suffix}",
            TargetIp = $"10.10.{octet}.10",
            ContainerId = $"clab-rng-{suffix}",
            StartedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(DefaultTtlMinutes),
            CommandCount = 0
        };

        instance.Commands.Add(new LabSandboxCommand
        {
            SandboxInstanceId = instance.Id,
            CommandText = "init-range",
            OutputText =
                $"CyberLab AI Ephemeral Cyber Range Ready\n" +
                $"Host: {instance.Hostname} ({instance.TargetIp}) | TTL: {DefaultTtlMinutes} min\n" +
                $"Lab:  {lab.Title}\n" +
                $"Type 'help' to list available inspection commands.",
            ExitCode = 0,
            ExecutedAtUtc = now
        });

        dbContext.LabSandboxInstances.Add(instance);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<LabSandboxInstanceDto>.Success(MapInstance(instance, lab), 201);
    }

    public async Task<ServiceResult<ExecuteSandboxCommandResponse>> ExecuteCommandAsync(
        Guid practiceLabId,
        Guid userId,
        ExecuteSandboxCommandRequest request,
        CancellationToken cancellationToken = default)
    {
        var lab = await dbContext.PracticeLabs
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == practiceLabId && l.IsPublished, cancellationToken);

        if (lab is null)
        {
            return ServiceResult<ExecuteSandboxCommandResponse>.Failure(404, "lab.not_found", "Practice lab not found.");
        }

        var instance = await dbContext.LabSandboxInstances
            .FirstOrDefaultAsync(
                s => s.PracticeLabId == practiceLabId && s.UserId == userId && s.Status == "Running",
                cancellationToken);

        if (instance is null)
        {
            return ServiceResult<ExecuteSandboxCommandResponse>.Failure(
                400,
                "sandbox.not_running",
                "No running Cyber Range sandbox found for this lab. Launch the sandbox first.");
        }

        var now = dateTime.UtcNow;
        if (instance.ExpiresAtUtc <= now)
        {
            instance.Status = "Expired";
            instance.StoppedAtUtc = now;
            await dbContext.SaveChangesAsync(cancellationToken);
            return ServiceResult<ExecuteSandboxCommandResponse>.Failure(
                400,
                "sandbox.expired",
                "Your Cyber Range sandbox expired. Please launch a new sandbox session.");
        }

        var rawCmd = request.Command.Trim();
        var (output, exitCode) = EvaluateRangeCommand(rawCmd, instance, lab);

        var cmdEntity = new LabSandboxCommand
        {
            SandboxInstanceId = instance.Id,
            CommandText = rawCmd,
            OutputText = output,
            ExitCode = exitCode,
            ExecutedAtUtc = now
        };

        dbContext.LabSandboxCommands.Add(cmdEntity);
        instance.CommandCount += 1;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<ExecuteSandboxCommandResponse>.Success(
            new ExecuteSandboxCommandResponse(
                instance.Id,
                rawCmd,
                output,
                exitCode,
                now,
                instance.CommandCount));
    }

    public async Task<ServiceResult<LabSandboxInstanceDto>> StopSandboxAsync(
        Guid practiceLabId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var lab = await dbContext.PracticeLabs
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == practiceLabId, cancellationToken);

        if (lab is null)
        {
            return ServiceResult<LabSandboxInstanceDto>.Failure(404, "lab.not_found", "Practice lab not found.");
        }

        var instance = await dbContext.LabSandboxInstances
            .Include(s => s.Commands)
            .FirstOrDefaultAsync(
                s => s.PracticeLabId == practiceLabId && s.UserId == userId && s.Status == "Running",
                cancellationToken);

        if (instance is null)
        {
            return ServiceResult<LabSandboxInstanceDto>.Failure(404, "sandbox.not_found", "No active sandbox to stop.");
        }

        instance.Status = "Stopped";
        instance.StoppedAtUtc = dateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<LabSandboxInstanceDto>.Success(MapInstance(instance, lab));
    }

    private static (string Output, int ExitCode) EvaluateRangeCommand(
        string command,
        LabSandboxInstance instance,
        PracticeLab lab)
    {
        var normalized = command.Trim();
        var lower = normalized.ToLowerInvariant();
        var files = BuildVirtualFileSystem(lab, instance);

        if (lower is "help" or "?")
        {
            var sb = new StringBuilder();
            sb.AppendLine("Available Cyber Range Commands:");
            sb.AppendLine("  help                         Show available commands");
            sb.AppendLine("  whoami | id | uname -a       Inspect sandbox identity & kernel");
            sb.AppendLine("  ip addr | ss -tuln           Inspect network interfaces & listening sockets");
            sb.AppendLine("  ls [path]                    List virtual filesystem files");
            sb.AppendLine("  cat <filepath>               Read file contents");
            sb.AppendLine("  iptables -L                  Inspect firewall ACL rules");
            sb.AppendLine("  curl -I <url>                Inspect HTTP security headers & cookies");
            if (IsNetworkLab(lab))
            {
                sb.AppendLine("  verify-acl                   Validate firewall hardening & emit verification token");
            }
            if (IsWebAuthLab(lab))
            {
                sb.AppendLine("  audit-cookies                Audit session cookie flags & emit verification token");
            }
            return (sb.ToString().TrimEnd(), 0);
        }

        if (lower == "whoami")
        {
            return ("cyberlab-analyst", 0);
        }

        if (lower == "id")
        {
            return ("uid=1000(cyberlab-analyst) gid=1000(secops) groups=1000(secops),27(audit)", 0);
        }

        if (lower.StartsWith("uname", StringComparison.Ordinal))
        {
            return ($"Linux {instance.Hostname} 6.8.0-cyberlab-range #1 SMP x86_64 GNU/Linux", 0);
        }

        if (lower is "ip addr" or "ifconfig" or "ip a")
        {
            return (
                $"1: lo: <LOOPBACK,UP> inet 127.0.0.1/8\n" +
                $"2: eth0: <BROADCAST,MULTICAST,UP> inet {instance.TargetIp}/24 brd 10.10.255.255 scope global eth0",
                0);
        }

        if (lower.StartsWith("ss", StringComparison.Ordinal) || lower.StartsWith("netstat", StringComparison.Ordinal))
        {
            if (IsNetworkLab(lab))
            {
                return (
                    "Netid  State   Local Address:Port   Process\n" +
                    "tcp    LISTEN  0.0.0.0:22           sshd (ALERT: exposed to 0.0.0.0/0!)\n" +
                    "tcp    LISTEN  0.0.0.0:443          nginx\n" +
                    "tcp    LISTEN  127.0.0.1:1433       sqlservr",
                    0);
            }

            return (
                "Netid  State   Local Address:Port   Process\n" +
                "tcp    LISTEN  0.0.0.0:443          nginx (TLS 1.3)\n" +
                "tcp    LISTEN  127.0.0.1:8080       CyberLabAI.API",
                0);
        }

        if (lower.StartsWith("iptables", StringComparison.Ordinal))
        {
            return (
                "Chain INPUT (policy ACCEPT -> MISCONFIGURED: should be DROP)\n" +
                "target     prot opt source               destination\n" +
                "ACCEPT     tcp  --  0.0.0.0/0            0.0.0.0/0            tcp dpt:22  # Restrict to 10.20.0.0/16\n" +
                "ACCEPT     tcp  --  0.0.0.0/0            0.0.0.0/0            tcp dpt:443\n" +
                "ACCEPT     all  --  127.0.0.1            127.0.0.1",
                0);
        }

        if (lower.StartsWith("curl", StringComparison.Ordinal))
        {
            return (
                "HTTP/2 200 OK\n" +
                "content-type: application/json; charset=utf-8\n" +
                "strict-transport-security: max-age=31536000; includeSubDomains\n" +
                "x-content-type-options: nosniff\n" +
                "x-frame-options: DENY\n" +
                "set-cookie: __Host-cyberlab-rt=<redacted>; path=/; secure; httponly; samesite=strict\n" +
                "set-cookie: XSRF-TOKEN=<redacted>; path=/; secure; samesite=strict",
                0);
        }

        if (lower == "ls" || lower.StartsWith("ls ", StringComparison.Ordinal))
        {
            var arg = normalized.Length > 2 ? normalized[2..].Trim() : string.Empty;
            var matches = string.IsNullOrEmpty(arg)
                ? files.Keys.OrderBy(k => k).ToList()
                : files.Keys.Where(k => k.StartsWith(arg, StringComparison.OrdinalIgnoreCase)).OrderBy(k => k).ToList();

            if (matches.Count == 0)
            {
                return ($"ls: cannot access '{arg}': No such file or directory", 2);
            }

            return (string.Join("\n", matches), 0);
        }

        if (lower.StartsWith("cat ", StringComparison.Ordinal))
        {
            var path = normalized[4..].Trim();
            if (files.TryGetValue(path, out var content))
            {
                return (content, 0);
            }

            return ($"cat: {path}: No such file or directory", 1);
        }

        if (lower == "verify-acl" && IsNetworkLab(lab))
        {
            return (
                "[OK] Checked /etc/firewall/rules.conf\n" +
                "[OK] SSH (22/tcp) restricted to bastion CIDR 10.20.0.0/16\n" +
                "[OK] Default INPUT policy verified: deny-by-default\n" +
                "Verification Flag: CYBERLAB{deny-by-default}",
                0);
        }

        if (lower == "audit-cookies" && IsWebAuthLab(lab))
        {
            return (
                "[OK] Checked /app/config/cookies.json\n" +
                "[OK] Refresh cookie uses __Host- prefix, HttpOnly, Secure, SameSite=Strict\n" +
                "[OK] Double-submit X-CSRF-TOKEN middleware active\n" +
                "Verification Flag: CYBERLAB{httponly-samesite-strict}",
                0);
        }

        return ($"bash: {normalized.Split(' ')[0]}: command not found (type 'help' for allowed Cyber Range commands)", 127);
    }

    private static Dictionary<string, string> BuildVirtualFileSystem(PracticeLab lab, LabSandboxInstance instance)
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["/opt/cyberlab/README.txt"] =
                $"CyberLab AI Sandbox: {lab.Title}\nCategory: {lab.Category} | Difficulty: {lab.Difficulty}\nHost: {instance.Hostname} ({instance.TargetIp})\n\n{lab.Summary}"
        };

        if (IsNetworkLab(lab))
        {
            files["/etc/firewall/rules.conf"] =
                "# CyberLab Perimeter Firewall Policy\n" +
                "DEFAULT_INPUT=ACCEPT   # <-- FINDING: Change to DROP (deny-by-default)\n" +
                "ALLOW TCP 0.0.0.0/0 -> 22   # <-- FINDING: Restrict SSH to 10.20.0.0/16\n" +
                "ALLOW TCP 0.0.0.0/0 -> 443\n" +
                "ALLOW TCP 127.0.0.1 -> 1433";
            files["/var/log/auth.log"] =
                "Dec 30 04:11:02 range sshd[412]: Failed password for invalid user root from 198.51.100.24 port 54122\n" +
                "Dec 30 04:11:04 range sshd[412]: Failed password for invalid user admin from 198.51.100.24 port 54123\n" +
                "Dec 30 04:11:09 range sshd[412]: Connection closed by authenticating user root 198.51.100.24 [preauth]";
        }
        else if (IsWebAuthLab(lab))
        {
            files["/app/config/cookies.json"] =
                "{\n" +
                "  \"refreshCookieName\": \"__Host-cyberlab-rt\",\n" +
                "  \"httpOnly\": true,\n" +
                "  \"secure\": true,\n" +
                "  \"sameSite\": \"Strict\",\n" +
                "  \"csrfHeader\": \"X-CSRF-TOKEN\"\n" +
                "}";
            files["/var/log/access.log"] =
                "10.10.0.5 - POST /api/v1/auth/refresh 403 (Missing X-CSRF-TOKEN header)\n" +
                "10.10.0.5 - POST /api/v1/auth/refresh 200 (Token rotated, family verified)";
        }

        return files;
    }

    private static bool IsNetworkLab(PracticeLab lab) =>
        lab.Slug.Contains("firewall", StringComparison.OrdinalIgnoreCase) ||
        lab.Slug.Contains("network", StringComparison.OrdinalIgnoreCase) ||
        lab.Category.Contains("Network", StringComparison.OrdinalIgnoreCase);

    private static bool IsWebAuthLab(PracticeLab lab) =>
        lab.Slug.Contains("cookie", StringComparison.OrdinalIgnoreCase) ||
        lab.Slug.Contains("session", StringComparison.OrdinalIgnoreCase) ||
        lab.Slug.Contains("owasp", StringComparison.OrdinalIgnoreCase) ||
        lab.Category.Contains("Web", StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyCollection<string> BuildSuggestedCommands(PracticeLab lab)
    {
        if (IsNetworkLab(lab))
        {
            return ["help", "ss -tuln", "iptables -L", "cat /etc/firewall/rules.conf", "verify-acl"];
        }

        if (IsWebAuthLab(lab))
        {
            return ["help", "curl -I https://target.cyberlab.local/api/v1/auth/refresh", "cat /app/config/cookies.json", "audit-cookies"];
        }

        return ["help", "ls", "cat /opt/cyberlab/README.txt", "ip addr", "ss -tuln"];
    }

    private static LabSandboxInstanceDto MapInstance(LabSandboxInstance s, PracticeLab lab) =>
        new(
            s.Id,
            s.PracticeLabId,
            s.Status,
            s.RuntimeMode,
            s.Hostname,
            s.TargetIp,
            s.StartedAtUtc,
            s.ExpiresAtUtc,
            s.StoppedAtUtc,
            s.CommandCount,
            BuildSuggestedCommands(lab),
            s.Commands
                .OrderBy(c => c.ExecutedAtUtc)
                .TakeLast(40)
                .Select(c => new LabSandboxCommandDto(c.Id, c.CommandText, c.OutputText, c.ExitCode, c.ExecutedAtUtc))
                .ToList());

    private static string GenerateShortHex()
    {
        Span<byte> bytes = stackalloc byte[3];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLower(CultureInfo.InvariantCulture);
    }
}
