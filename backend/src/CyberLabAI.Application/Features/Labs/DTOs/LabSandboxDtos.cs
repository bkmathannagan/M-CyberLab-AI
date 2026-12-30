using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Labs.DTOs;

public sealed record LabSandboxCommandDto(
    Guid Id,
    string CommandText,
    string OutputText,
    int ExitCode,
    DateTime ExecutedAtUtc);

public sealed record LabSandboxInstanceDto(
    Guid Id,
    Guid PracticeLabId,
    string Status,
    string RuntimeMode,
    string Hostname,
    string TargetIp,
    DateTime StartedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? StoppedAtUtc,
    int CommandCount,
    IReadOnlyCollection<string> SuggestedCommands,
    IReadOnlyCollection<LabSandboxCommandDto> RecentCommands);

public sealed class ExecuteSandboxCommandRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(500)]
    public string Command { get; init; } = string.Empty;
}

public sealed record ExecuteSandboxCommandResponse(
    Guid SandboxInstanceId,
    string CommandText,
    string OutputText,
    int ExitCode,
    DateTime ExecutedAtUtc,
    int TotalCommandCount);
