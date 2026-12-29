using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Dashboard.DTOs;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Identity;

/// <summary>
/// Builds the authenticated user's dashboard summary directly from SQL Server data.
/// </summary>
public sealed class DashboardService(
    UserManager<ApplicationUser> userManager,
    CyberLabDbContext dbContext) : IDashboardService
{
    public async Task<ServiceResult<DashboardSummaryResponse>> GetSummaryAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ServiceResult<DashboardSummaryResponse>.Failure(
                404,
                "user_not_found",
                "User account could not be found.");
        }

        if (!user.IsActive)
        {
            return ServiceResult<DashboardSummaryResponse>.Failure(
                403,
                "account_inactive",
                "Account is inactive.");
        }

        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToArray();

        var recentTokens = await dbContext.RefreshTokens
            .AsNoTracking()
            .Where(t => t.UserId == user.Id)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Take(5)
            .ToListAsync(cancellationToken);

        var activities = new List<DashboardActivityItemDto>();

        if (user.LastLoginAtUtc.HasValue)
        {
            activities.Add(new DashboardActivityItemDto(
                $"login-{user.LastLoginAtUtc.Value.Ticks}",
                "auth",
                "Signed in to CyberLab AI",
                "Authenticated session started.",
                user.LastLoginAtUtc.Value));
        }

        if (profile?.UpdatedAtUtc is not null)
        {
            activities.Add(new DashboardActivityItemDto(
                $"profile-{profile.UpdatedAtUtc.Value.Ticks}",
                "profile",
                "Updated profile details",
                "Account profile metadata saved.",
                profile.UpdatedAtUtc.Value));
        }

        foreach (var token in recentTokens.Take(3))
        {
            activities.Add(new DashboardActivityItemDto(
                $"session-{token.Id}",
                "security",
                token.IsRevoked ? "Session token rotated or revoked" : "Active secure session issued",
                token.RevocationReason ?? "Encrypted refresh token issued.",
                token.RevokedAtUtc ?? token.CreatedAtUtc));
        }

        activities.Add(new DashboardActivityItemDto(
            $"registered-{user.Id}",
            "account",
            "Account created",
            "Welcome to CyberLab AI.",
            user.CreatedAtUtc));

        var orderedActivities = activities
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(6)
            .ToArray();

        var displayName = !string.IsNullOrWhiteSpace(profile?.DisplayName)
            ? profile.DisplayName
            : !string.IsNullOrWhiteSpace(profile?.FirstName)
                ? $"{profile.FirstName} {profile.LastName}".Trim()
                : user.Email ?? "Learner";

        // Learning modules (Courses, Labs, Quizzes) are not yet provisioned;
        // return real empty collections and zero metrics from the backend.
        var progress = new DashboardLearningProgressDto(
            OverallPercentage: 0,
            EnrolledCoursesCount: 0,
            CompletedLessonsCount: 0,
            TotalLessonsCount: 0,
            CompletedLabsCount: 0,
            TotalLabsCount: 0,
            AverageQuizScore: null,
            CompletedQuizzesCount: 0);

        var summary = new DashboardSummaryResponse(
            user.Id,
            displayName,
            user.Email ?? string.Empty,
            roles,
            user.LastLoginAtUtc,
            progress,
            [],
            orderedActivities,
            []);

        return ServiceResult<DashboardSummaryResponse>.Success(summary);
    }
}
