using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

public sealed class LabSandboxInstance : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid PracticeLabId { get; set; }
    public PracticeLab PracticeLab { get; set; } = null!;

    /// <summary>
    /// Running, Stopped, or Expired.
    /// </summary>
    public string Status { get; set; } = "Running";

    /// <summary>
    /// VirtualRange or DockerContainer.
    /// </summary>
    public string RuntimeMode { get; set; } = "VirtualRange";

    public string Hostname { get; set; } = string.Empty;
    public string TargetIp { get; set; } = string.Empty;
    public string? ContainerId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? StoppedAtUtc { get; set; }
    public int CommandCount { get; set; }

    public ICollection<LabSandboxCommand> Commands { get; set; } = new List<LabSandboxCommand>();
}

public sealed class LabSandboxCommand : BaseEntity
{
    public Guid SandboxInstanceId { get; set; }
    public LabSandboxInstance SandboxInstance { get; set; } = null!;

    public string CommandText { get; set; } = string.Empty;
    public string OutputText { get; set; } = string.Empty;
    public int ExitCode { get; set; }
    public DateTime ExecutedAtUtc { get; set; }
}
