using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

public sealed class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Domain { get; set; }

    /// <summary>
    /// Free (5 seats), Pro (25 seats), or Enterprise (250 seats).
    /// </summary>
    public string PlanTier { get; set; } = "Free";
    public int MaxSeats { get; set; } = 5;
    public bool IsActive { get; set; } = true;
    public Guid OwnerUserId { get; set; }

    public ICollection<OrganizationMember> Members { get; set; } = new List<OrganizationMember>();
}

public sealed class OrganizationMember : BaseEntity
{
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    public Guid UserId { get; set; }

    /// <summary>
    /// Owner, Manager, or Member.
    /// </summary>
    public string OrgRole { get; set; } = "Member";
    public DateTime JoinedAtUtc { get; set; }
}
