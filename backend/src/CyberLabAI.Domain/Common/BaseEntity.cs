namespace CyberLabAI.Domain.Common;

/// <summary>
/// Base class for domain entities providing identity and UTC audit metadata.
/// </summary>
public abstract class BaseEntity : IAuditableEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }
}
