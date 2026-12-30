using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Courses.DTOs;

public sealed record CourseListItemDto(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string Category,
    string Difficulty,
    int EstimatedDurationMinutes,
    string? ThumbnailUrl,
    bool IsPublished,
    int LessonCount,
    bool IsEnrolled,
    int CompletedLessonsCount,
    int ProgressPercentage);

public sealed record LessonDto(
    Guid Id,
    Guid CourseId,
    string Title,
    string Summary,
    string ContentMarkdown,
    int OrderIndex,
    int EstimatedMinutes,
    bool IsPublished,
    bool IsCompleted,
    DateTime? CompletedAtUtc);

public sealed record CourseDetailDto(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string Description,
    string Category,
    string Difficulty,
    int EstimatedDurationMinutes,
    string? ThumbnailUrl,
    bool IsPublished,
    Guid? InstructorId,
    bool IsEnrolled,
    DateTime? EnrolledAtUtc,
    DateTime? CompletedAtUtc,
    int CompletedLessonsCount,
    int TotalLessonsCount,
    int ProgressPercentage,
    IReadOnlyCollection<LessonDto> Lessons);

public sealed class CreateCourseRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Summary { get; init; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(Beginner|Intermediate|Advanced)$", ErrorMessage = "Difficulty must be Beginner, Intermediate, or Advanced.")]
    public string Difficulty { get; init; } = "Beginner";

    [Range(5, 10000)]
    public int EstimatedDurationMinutes { get; init; } = 60;

    [Url]
    [MaxLength(512)]
    public string? ThumbnailUrl { get; init; }

    public bool IsPublished { get; init; } = true;
}

public sealed class UpdateCourseRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Summary { get; init; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(Beginner|Intermediate|Advanced)$", ErrorMessage = "Difficulty must be Beginner, Intermediate, or Advanced.")]
    public string Difficulty { get; init; } = "Beginner";

    [Range(5, 10000)]
    public int EstimatedDurationMinutes { get; init; } = 60;

    [Url]
    [MaxLength(512)]
    public string? ThumbnailUrl { get; init; }

    public bool IsPublished { get; init; } = true;
}

public sealed class CreateLessonRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Summary { get; init; } = string.Empty;

    [Required]
    [MaxLength(20000)]
    public string ContentMarkdown { get; init; } = string.Empty;

    [Range(1, 1000)]
    public int OrderIndex { get; init; } = 1;

    [Range(1, 600)]
    public int EstimatedMinutes { get; init; } = 15;

    public bool IsPublished { get; init; } = true;
}

public sealed class UpdateLessonRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Summary { get; init; } = string.Empty;

    [Required]
    [MaxLength(20000)]
    public string ContentMarkdown { get; init; } = string.Empty;

    [Range(1, 1000)]
    public int OrderIndex { get; init; } = 1;

    [Range(1, 600)]
    public int EstimatedMinutes { get; init; } = 15;

    public bool IsPublished { get; init; } = true;
}

public sealed class UpdateLessonProgressRequest
{
    public bool IsCompleted { get; init; } = true;
}

public sealed record EnrollmentResponse(
    Guid CourseId,
    bool IsEnrolled,
    DateTime EnrolledAtUtc,
    DateTime? CompletedAtUtc);

public sealed record LessonProgressResponse(
    Guid CourseId,
    Guid LessonId,
    bool IsCompleted,
    DateTime? CompletedAtUtc,
    int CompletedLessonsCount,
    int TotalLessonsCount,
    int CourseProgressPercentage,
    bool CourseCompleted);
