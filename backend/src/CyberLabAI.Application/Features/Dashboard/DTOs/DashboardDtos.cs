namespace CyberLabAI.Application.Features.Dashboard.DTOs;

public sealed record DashboardLearningProgressDto(
    int OverallPercentage,
    int EnrolledCoursesCount,
    int CompletedLessonsCount,
    int TotalLessonsCount,
    int CompletedLabsCount,
    int TotalLabsCount,
    double? AverageQuizScore,
    int CompletedQuizzesCount);

public sealed record DashboardActivityItemDto(
    string Id,
    string Type,
    string Title,
    string Description,
    DateTime OccurredAtUtc);

public sealed record DashboardCourseSummaryDto(
    Guid Id,
    string Title,
    string Category,
    int ProgressPercentage);

public sealed record DashboardRecommendationDto(
    Guid Id,
    string Title,
    string Category,
    string Difficulty);

public sealed record DashboardSummaryResponse(
    Guid UserId,
    string DisplayName,
    string Email,
    IReadOnlyCollection<string> Roles,
    DateTime? LastLoginAtUtc,
    DashboardLearningProgressDto LearningProgress,
    IReadOnlyCollection<DashboardCourseSummaryDto> EnrolledCourses,
    IReadOnlyCollection<DashboardActivityItemDto> RecentActivities,
    IReadOnlyCollection<DashboardRecommendationDto> RecommendedLearning);
