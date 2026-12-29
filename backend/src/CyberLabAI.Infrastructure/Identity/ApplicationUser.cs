using CyberLabAI.Domain.Common;
using CyberLabAI.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CyberLabAI.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity user entity for CyberLab AI.
/// Passwords are stored exclusively as salted cryptographic hashes via Identity's PasswordHash.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>, IAuditableEntity
{
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public UserProfile? Profile { get; set; }
    public UserPreference? Preference { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
