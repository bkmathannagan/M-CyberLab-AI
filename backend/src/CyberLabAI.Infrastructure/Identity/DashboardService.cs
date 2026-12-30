using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Dashboard.DTOs;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Identity;

/// <summary>
/// Builds the authenticated user's dashboard summary directly from SQL Server data,
/// including real enrolled courses, lesson completion progress, recommendations, and activities.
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

        // Real enrollments & lesson completion metrics
        var enrollments = await dbContext.CourseEnrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .ThenInclude(c => c!.Lessons)
            .Where(e => e.UserId == user.Id && e.Course != null)
            .OrderByDescending(e => e.LastAccessedAtUtc ?? e.EnrolledAtUtc)
            .ToListAsync(cancellationToken);

        var enrolledCourseIds = enrollments.Select(e => e.CourseId).ToHashSet();

        var completedProgressRecords = await dbContext.LessonProgresses
            .AsNoTracking()
            .Include(p => p.Lesson)
            .Where(p => p.UserId == user.Id && p.IsCompleted)
            .OrderByDescending(p => p.CompletedAtUtc ?? p.UpdatedAtUtc ?? p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var completedByCourse = completedProgressRecords
            .GroupBy(p => p.CourseId)
            .ToDictionary(g => g.Key, g => g.Count());

        var enrolledCourseSummaries = new List<DashboardCourseSummaryDto>(enrollments.Count);
        var totalLessonsAcrossEnrolled = 0;
        var completedLessonsAcrossEnrolled = 0;

        foreach (var enrollment in enrollments)
        {
            var course = enrollment.Course!;
            var courseTotalLessons = course.Lessons.Count(l => l.IsPublished);
            var courseCompleted = Math.Min(completedByCourse.GetValueOrDefault(course.Id, 0), courseTotalLessons);

            totalLessonsAcrossEnrolled += courseTotalLessons;
            completedLessonsAcrossEnrolled += courseCompleted;

            var coursePct = courseTotalLessons > 0
                ? (int)Math.Round(courseCompleted * 100.0 / courseTotalLessons)
                : 0;

            enrolledCourseSummaries.Add(new DashboardCourseSummaryDto(
                course.Id,
                course.Title,
                course.Category,
                coursePct));
        }

        var overallPercentage = totalLessonsAcrossEnrolled > 0
            ? (int)Math.Round(completedLessonsAcrossEnrolled * 100.0 / totalLessonsAcrossEnrolled)
            : 0;

        // Recommended learning: real published courses not yet enrolled by this user
        var recommendedCourses = await dbContext.Courses
            .AsNoTracking()
            .Where(c => c.IsPublished && !enrolledCourseIds.Contains(c.Id))
            .OrderBy(c => c.Difficulty == "Beginner" ? 0 : c.Difficulty == "Intermediate" ? 1 : 2)
            .ThenByDescending(c => c.CreatedAtUtc)
            .Take(6)
            .Select(c => new DashboardRecommendationDto(c.Id, c.Title, c.Category, c.Difficulty))
            .ToListAsync(cancellationToken);

        // Recent activities combining real learning events and security/account events
        var activities = new List<DashboardActivityItemDto>();

        foreach (var enrollment in enrollments.Take(3))
        {
            activities.Add(new DashboardActivityItemDto(
                $"enroll-{enrollment.Id}",
                "course",
                $"Enrolled in {enrollment.Course!.Title}",
                enrollment.CompletedAtUtc.HasValue
                    ? "Course completed."
                    : $"Category: {enrollment.Course.Category}",
                enrollment.EnrolledAtUtc));
        }

        foreach (var lp in completedProgressRecords.Take(3))
        {
            if (lp.Lesson is not null)
            {
                activities.Add(new DashboardActivityItemDto(
                    $"lesson-{lp.Id}",
                    "lesson",
                    $"Completed lesson: {lp.Lesson.Title}",
                    "Lesson progress saved.",
                    lp.CompletedAtUtc ?? lp.UpdatedAtUtc ?? lp.CreatedAtUtc));
            }
        }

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

        var recentTokens = await dbContext.RefreshTokens
            .AsNoTracking()
            .Where(t => t.UserId == user.Id)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Take(2)
            .ToListAsync(cancellationToken);

        foreach (var token in recentTokens)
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

        var progress = new DashboardLearningProgressDto(
            OverallPercentage: overallPercentage,
            EnrolledCoursesCount: enrolledCourseSummaries.Count,
            CompletedLessonsCount: completedLessonsAcrossEnrolled,
            TotalLessonsCount: totalLessonsAcrossEnrolled,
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
            enrolledCourseSummaries,
            orderedActivities,
            recommendedCourses);

        return ServiceResult<DashboardSummaryResponse>.Success(summary);
    }
}
