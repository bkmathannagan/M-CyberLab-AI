using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

public sealed class Certificate : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? CourseId { get; set; }
    public Guid? PracticeLabId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string VerificationCode { get; set; } = string.Empty;
    public DateTime IssuedAtUtc { get; set; }
}

public sealed class UserNotification : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Category { get; set; } = "System";
    public bool IsRead { get; set; }
}
