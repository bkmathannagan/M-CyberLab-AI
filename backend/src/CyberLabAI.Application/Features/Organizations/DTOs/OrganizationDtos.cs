using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Organizations.DTOs;

public sealed record OrganizationListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string? Domain,
    string PlanTier,
    int MaxSeats,
    int ActiveMembersCount,
    string CurrentUserOrgRole,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record OrganizationMemberDto(
    Guid UserId,
    string Email,
    string DisplayName,
    string OrgRole,
    DateTime JoinedAtUtc,
    int TotalPoints,
    int CompletedLabs,
    int PassedQuizzes,
    int CompletedLessons);

public sealed record OrganizationDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? Domain,
    string PlanTier,
    int MaxSeats,
    int ActiveMembersCount,
    string CurrentUserOrgRole,
    bool IsActive,
    int TeamTotalPoints,
    int TeamCompletedLabs,
    int TeamPassedQuizzes,
    DateTime CreatedAtUtc,
    IReadOnlyCollection<OrganizationMemberDto> Members);

public sealed class CreateOrganizationRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(200)]
    public string? Domain { get; init; }
}

public sealed class AddOrganizationMemberRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [RegularExpression("^(Manager|Member)$", ErrorMessage = "OrgRole must be Manager or Member.")]
    public string OrgRole { get; init; } = "Member";
}

public sealed class UpdateOrganizationPlanRequest
{
    [Required]
    [RegularExpression("^(Free|Pro|Enterprise)$", ErrorMessage = "PlanTier must be Free, Pro, or Enterprise.")]
    public string PlanTier { get; init; } = "Free";
}
