using CyberLabAI.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace CyberLabAI.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity role entity for CyberLab AI.
/// </summary>
public sealed class ApplicationRole : IdentityRole<Guid>, IAuditableEntity
{
    public ApplicationRole()
    {
    }

    public ApplicationRole(string roleName, string? description = null, bool isSystemRole = false)
        : base(roleName)
    {
        Description = description;
        IsSystemRole = isSystemRole;
    }

    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }
}
