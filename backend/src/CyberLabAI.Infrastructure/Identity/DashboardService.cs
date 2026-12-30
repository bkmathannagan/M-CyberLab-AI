using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Dashboard.DTOs;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Identity;

/// <summary>
/// Builds the authenticated user's dashboard summary directly from SQL Server data:
/// enrolled courses, lesson completion, practice labs, quiz performance, recommendations, and activities.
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

        // 1. Real enrollments & lesson completion metrics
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

        // 2. Real Practice Labs metrics
        var totalPublishedLabs = await dbContext.PracticeLabs
            .AsNoTracking()
            .CountAsync(l => l.IsPublished, cancellationToken);

        var userLabSessions = await dbContext.LabSessions
            .AsNoTracking()
            .Include(s => s.PracticeLab)
            .Where(s => s.UserId == user.Id)
            .OrderByDescending(s => s.CompletedAtUtc ?? s.StartedAtUtc)
            .ToListAsync(cancellationToken);

        var completedLabsCount = userLabSessions.Count(s => s.IsCompleted);

        // 3. Real Quiz Performance metrics
        var userQuizAttempts = await dbContext.QuizAttempts
            .AsNoTracking()
            .Include(a => a.Quiz)
            .Where(a => a.UserId == user.Id)
            .OrderByDescending(a => a.SubmittedAtUtc)
            .ToListAsync(cancellationToken);

        var completedQuizzesCount = userQuizAttempts.Count;
        double? averageQuizScore = completedQuizzesCount > 0
            ? Math.Round(userQuizAttempts.Average(a => a.ScorePercentage), 1)
            : null;

        // Overall progress blends enrolled lessons + published labs
        var totalUnits = totalLessonsAcrossEnrolled + totalPublishedLabs;
        var completedUnits = completedLessonsAcrossEnrolled + completedLabsCount;
        var overallPercentage = totalUnits > 0
            ? (int)Math.Round(completedUnits * 100.0 / totalUnits)
            : 0;

        // 4. Recommended learning: published courses not yet enrolled
        var recommendedCourses = await dbContext.Courses
            .AsNoTracking()
            .Where(c => c.IsPublished && !enrolledCourseIds.Contains(c.Id))
            .OrderBy(c => c.Difficulty == "Beginner" ? 0 : c.Difficulty == "Intermediate" ? 1 : 2)
            .ThenByDescending(c => c.CreatedAtUtc)
            .Take(6)
            .Select(c => new DashboardRecommendationDto(c.Id, c.Title, c.Category, c.Difficulty))
            .ToListAsync(cancellationToken);

        // 5. Recent activities across courses, labs, quizzes, and account security
        var activities = new List<DashboardActivityItemDto>();

        foreach (var attempt in userQuizAttempts.Take(3))
        {
            if (attempt.Quiz is not null)
            {
                activities.Add(new DashboardActivityItemDto(
                    $"quiz-{attempt.Id}",
                    "quiz",
                    $"Completed quiz: {attempt.Quiz.Title}",
                    $"Scored {attempt.ScorePercentage:0.#}% ({attempt.CorrectAnswers}/{attempt.TotalQuestions}) — {(attempt.Passed ? "Passed" : "Review recommended")}.",
                    attempt.SubmittedAtUtc));
            }
        }

        foreach (var labSession in userLabSessions.Take(3))
        {
            if (labSession.PracticeLab is not null)
            {
                activities.Add(new DashboardActivityItemDto(
                    $"lab-{labSession.Id}",
                    "lab",
                    labSession.IsCompleted
                        ? $"Completed lab: {labSession.PracticeLab.Title}"
                        : $"Started lab: {labSession.PracticeLab.Title}",
                    $"Earned {labSession.EarnedPoints} pts.",
                    labSession.CompletedAtUtc ?? labSession.StartedAtUtc));
            }
        }

        foreach (var enrollment in enrollments.Take(2))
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

        foreach (var lp in completedProgressRecords.Take(2))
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
            CompletedLabsCount: completedLabsCount,
            TotalLabsCount: totalPublishedLabs,
            AverageQuizScore: averageQuizScore,
            CompletedQuizzesCount: completedQuizzesCount);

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
