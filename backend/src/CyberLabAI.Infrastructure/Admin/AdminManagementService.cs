using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Admin.DTOs;
using CyberLabAI.Domain.Constants;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Admin;

public sealed class AdminManagementService(
    CyberLabDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IDateTimeProvider dateTime) : IAdminManagementService
{
    public async Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var totalUsers = await dbContext.Users.CountAsync(cancellationToken);
        var activeUsers = await dbContext.Users.CountAsync(u => u.IsActive, cancellationToken);
        var totalCourses = await dbContext.Courses.CountAsync(cancellationToken);
        var publishedCourses = await dbContext.Courses.CountAsync(c => c.IsPublished, cancellationToken);
        var totalQuizzes = await dbContext.Quizzes.CountAsync(cancellationToken);
        var totalQuizAttempts = await dbContext.QuizAttempts.CountAsync(cancellationToken);
        var totalPracticeLabs = await dbContext.PracticeLabs.CountAsync(cancellationToken);
        var completedLabSessions = await dbContext.LabSessions.CountAsync(s => s.CompletedAtUtc != null, cancellationToken);
        var totalTutorConversations = await dbContext.TutorConversations.CountAsync(cancellationToken);

        var allRoles = await dbContext.Roles
            .AsNoTracking()
            .Select(r => new { r.Id, Name = r.Name ?? "Unknown" })
            .ToListAsync(cancellationToken);

        var userRoleCounts = await dbContext.UserRoles
            .AsNoTracking()
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count, cancellationToken);

        var roleCounts = allRoles
            .Select(r => new RoleCountDto(r.Name, userRoleCounts.GetValueOrDefault(r.Id, 0)))
            .OrderByDescending(x => x.UserCount)
            .ThenBy(x => x.Role)
            .ToList();

        var recentLogs = await GetAuditLogsAsync(15, cancellationToken);

        return new AdminOverviewDto(
            totalUsers,
            activeUsers,
            totalUsers - activeUsers,
            totalCourses,
            publishedCourses,
            totalQuizzes,
            totalQuizAttempts,
            totalPracticeLabs,
            completedLabSessions,
            totalTutorConversations,
            roleCounts,
            recentLogs);
    }

    public async Task<IReadOnlyCollection<AdminUserItemDto>> GetUsersAsync(
        string? search,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Profile)
            .OrderByDescending(u => u.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var roleLookup = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            select new { ur.UserId, RoleName = r.Name ?? string.Empty }
        ).ToListAsync(cancellationToken);

        var rolesByUser = roleLookup
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyCollection<string>)g.Select(x => x.RoleName).OrderBy(x => x).ToList());

        var items = users.Select(u => new AdminUserItemDto(
            u.Id,
            u.Email ?? string.Empty,
            u.Profile?.FirstName ?? string.Empty,
            u.Profile?.LastName ?? string.Empty,
            u.Profile?.DisplayName ?? u.Email ?? string.Empty,
            u.IsActive,
            u.EmailConfirmed,
            u.CreatedAtUtc,
            u.LastLoginAtUtc,
            rolesByUser.GetValueOrDefault(u.Id, Array.Empty<string>())));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(u =>
                u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.LastName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(role) && !string.Equals(role, "All", StringComparison.OrdinalIgnoreCase))
        {
            items = items.Where(u => u.Roles.Any(r => string.Equals(r, role.Trim(), StringComparison.OrdinalIgnoreCase)));
        }

        return items.ToList();
    }

    public async Task<ServiceResult<AdminUserItemDto>> UpdateUserStatusAsync(
        Guid actorUserId,
        Guid targetUserId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        if (actorUserId == targetUserId && !isActive)
        {
            return ServiceResult<AdminUserItemDto>.Failure(400, "admin.self_deactivate", "Administrators cannot deactivate their own account.");
        }

        var targetUser = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (targetUser is null)
        {
            return ServiceResult<AdminUserItemDto>.Failure(404, "admin.user_not_found", "User not found.");
        }

        targetUser.IsActive = isActive;

        if (!isActive)
        {
            var now = dateTime.UtcNow;
            var activeTokens = await dbContext.RefreshTokens
                .Where(t => t.UserId == targetUserId && t.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAtUtc = now;
                token.RevocationReason = "Account deactivated by administrator.";
            }
        }

        await WriteAuditLogAsync(
            actorUserId,
            isActive ? "USER_ACTIVATED" : "USER_DEACTIVATED",
            "User",
            targetUserId.ToString(),
            $"{(isActive ? "Activated" : "Deactivated")} user account {targetUser.Email}.",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        var roles = await userManager.GetRolesAsync(targetUser);
        return ServiceResult<AdminUserItemDto>.Success(MapUser(targetUser, roles));
    }

    public async Task<ServiceResult<AdminUserItemDto>> UpdateUserRolesAsync(
        Guid actorUserId,
        bool actorIsSuperAdmin,
        Guid targetUserId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var validRoleNames = SystemRoles.All.Select(r => r.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var normalizedRequested = roles
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedRequested.Count == 0 || normalizedRequested.Any(r => !validRoleNames.Contains(r)))
        {
            return ServiceResult<AdminUserItemDto>.Failure(400, "admin.invalid_roles", "One or more specified roles are invalid.");
        }

        var canonicalRequested = normalizedRequested
            .Select(r => SystemRoles.All.First(sr => string.Equals(sr.Name, r, StringComparison.OrdinalIgnoreCase)).Name)
            .ToList();

        var targetUser = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);

        if (targetUser is null)
        {
            return ServiceResult<AdminUserItemDto>.Failure(404, "admin.user_not_found", "User not found.");
        }

        var currentRoles = await userManager.GetRolesAsync(targetUser);

        var involvesSuperAdminChange =
            canonicalRequested.Contains(SystemRoles.SuperAdmin) != currentRoles.Contains(SystemRoles.SuperAdmin);
        if (involvesSuperAdminChange && !actorIsSuperAdmin)
        {
            return ServiceResult<AdminUserItemDto>.Failure(403, "admin.superadmin_required", "Only a SuperAdmin can assign or remove the SuperAdmin role.");
        }

        if (actorUserId == targetUserId &&
            !canonicalRequested.Contains(SystemRoles.Admin) &&
            !canonicalRequested.Contains(SystemRoles.SuperAdmin))
        {
            return ServiceResult<AdminUserItemDto>.Failure(400, "admin.self_demote", "Administrators cannot remove their own administrative role.");
        }

        var toAdd = canonicalRequested.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToList();
        var toRemove = currentRoles.Except(canonicalRequested, StringComparer.OrdinalIgnoreCase).ToList();

        if (toRemove.Count > 0)
        {
            var removeRes = await userManager.RemoveFromRolesAsync(targetUser, toRemove);
            if (!removeRes.Succeeded)
            {
                return ServiceResult<AdminUserItemDto>.Failure(400, "admin.role_remove_failed", "Failed to update user roles.");
            }
        }

        if (toAdd.Count > 0)
        {
            var addRes = await userManager.AddToRolesAsync(targetUser, toAdd);
            if (!addRes.Succeeded)
            {
                return ServiceResult<AdminUserItemDto>.Failure(400, "admin.role_add_failed", "Failed to assign new user roles.");
            }
        }

        await WriteAuditLogAsync(
            actorUserId,
            "USER_ROLES_UPDATED",
            "User",
            targetUserId.ToString(),
            $"Updated roles for {targetUser.Email} to [{string.Join(", ", canonicalRequested)}].",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        var updatedRoles = await userManager.GetRolesAsync(targetUser);
        return ServiceResult<AdminUserItemDto>.Success(MapUser(targetUser, updatedRoles));
    }

    public async Task<IReadOnlyCollection<AdminAuditLogDto>> GetAuditLogsAsync(
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var capped = Math.Clamp(limit, 1, 200);
        return await dbContext.AdminAuditLogs
            .AsNoTracking()
            .OrderByDescending(l => l.OccurredAtUtc)
            .Take(capped)
            .Select(l => new AdminAuditLogDto(
                l.Id,
                l.ActorUserId,
                l.ActorEmail,
                l.Action,
                l.TargetEntityType,
                l.TargetEntityId,
                l.Summary,
                l.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    private async Task WriteAuditLogAsync(
        Guid actorUserId,
        string action,
        string targetType,
        string targetId,
        string summary,
        CancellationToken cancellationToken)
    {
        var actorEmail = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == actorUserId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken) ?? "unknown@cyberlab.ai";

        dbContext.AdminAuditLogs.Add(new AdminAuditLog
        {
            ActorUserId = actorUserId,
            ActorEmail = actorEmail,
            Action = action,
            TargetEntityType = targetType,
            TargetEntityId = targetId,
            Summary = summary,
            OccurredAtUtc = dateTime.UtcNow
        });
    }

    private static AdminUserItemDto MapUser(ApplicationUser u, IList<string> roles) =>
        new(
            u.Id,
            u.Email ?? string.Empty,
            u.Profile?.FirstName ?? string.Empty,
            u.Profile?.LastName ?? string.Empty,
            u.Profile?.DisplayName ?? u.Email ?? string.Empty,
            u.IsActive,
            u.EmailConfirmed,
            u.CreatedAtUtc,
            u.LastLoginAtUtc,
            roles.OrderBy(r => r).ToList());
}
