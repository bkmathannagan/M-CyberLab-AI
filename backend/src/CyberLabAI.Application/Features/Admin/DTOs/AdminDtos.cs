using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Admin.DTOs;

public sealed record RoleCountDto(string Role, int UserCount);

public sealed record AdminAuditLogDto(
    Guid Id,
    Guid ActorUserId,
    string ActorEmail,
    string Action,
    string TargetEntityType,
    string TargetEntityId,
    string Summary,
    DateTime OccurredAtUtc);

public sealed record AdminOverviewDto(
    int TotalUsers,
    int ActiveUsers,
    int InactiveUsers,
    int TotalCourses,
    int PublishedCourses,
    int TotalQuizzes,
    int TotalQuizAttempts,
    int TotalPracticeLabs,
    int CompletedLabSessions,
    int TotalTutorConversations,
    IReadOnlyCollection<RoleCountDto> RoleDistribution,
    IReadOnlyCollection<AdminAuditLogDto> RecentAuditLogs);

public sealed record AdminUserItemDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string DisplayName,
    bool IsActive,
    bool EmailConfirmed,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc,
    IReadOnlyCollection<string> Roles);

public sealed class UpdateUserStatusRequest
{
    public bool IsActive { get; init; }
}

public sealed class UpdateUserRolesRequest
{
    [Required]
    [MinLength(1)]
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}
