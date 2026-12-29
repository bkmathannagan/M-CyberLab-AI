using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

/// <summary>
/// Stores per-user UI, locale, and notification preferences (1:1 with ApplicationUser).
/// </summary>
public sealed class UserPreference : BaseEntity
{
    public Guid UserId { get; set; }
    public string Theme { get; set; } = "system";
    public string Language { get; set; } = "en-US";
    public string TimeZoneId { get; set; } = "UTC";
    public bool EmailNotificationsEnabled { get; set; } = true;
    public bool PushNotificationsEnabled { get; set; } = true;
    public bool SecurityAlertsEnabled { get; set; } = true;
}
