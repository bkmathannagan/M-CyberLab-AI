namespace CyberLabAI.Domain.Common;

/// <summary>
/// Contract for entities that track UTC creation and modification metadata.
/// </summary>
public interface IAuditableEntity
{
    DateTime CreatedAtUtc { get; set; }
    string? CreatedBy { get; set; }
    DateTime? UpdatedAtUtc { get; set; }
    string? UpdatedBy { get; set; }
}
