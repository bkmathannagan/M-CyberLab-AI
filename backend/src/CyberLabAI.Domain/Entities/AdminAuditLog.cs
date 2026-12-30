using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

public sealed class AdminAuditLog : BaseEntity
{
    public Guid ActorUserId { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TargetEntityType { get; set; } = string.Empty;
    public string TargetEntityId { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
}
