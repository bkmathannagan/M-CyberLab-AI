using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

/// <summary>
/// Stores extended profile information for an authenticated user (1:1 with ApplicationUser).
/// </summary>
public sealed class UserProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Organization { get; set; }
    public string? JobTitle { get; set; }
    public string? CountryCode { get; set; }
}
