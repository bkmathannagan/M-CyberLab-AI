using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Labs.DTOs;

public sealed record PracticeLabListItemDto(
    Guid Id,
    Guid? CourseId,
    string Title,
    string Slug,
    string Summary,
    string Category,
    string Difficulty,
    int EstimatedMinutes,
    int TaskCount,
    int TotalPoints,
    bool IsStarted,
    bool IsCompleted,
    int CompletedTasksCount,
    int ProgressPercentage);

public sealed record LabTaskDto(
    Guid Id,
    int OrderIndex,
    string Title,
    string Instructions,
    string? Hint,
    bool RequiresFlag,
    int Points,
    bool IsCompleted);

public sealed record PracticeLabDetailDto(
    Guid Id,
    Guid? CourseId,
    string Title,
    string Slug,
    string Summary,
    string ScenarioMarkdown,
    string Category,
    string Difficulty,
    int EstimatedMinutes,
    bool IsStarted,
    bool IsCompleted,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    int EarnedPoints,
    int TotalPoints,
    int CompletedTasksCount,
    int TotalTasksCount,
    int ProgressPercentage,
    IReadOnlyCollection<LabTaskDto> Tasks);

public sealed class CreateLabTaskRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Instructions { get; init; } = string.Empty;

    [MaxLength(500)]
    public string? Hint { get; init; }

    public bool RequiresFlag { get; init; }

    [MaxLength(256)]
    public string? ExpectedFlag { get; init; }

    [Range(5, 500)]
    public int Points { get; init; } = 25;

    [Range(1, 200)]
    public int OrderIndex { get; init; } = 1;
}

public sealed class CreatePracticeLabRequest
{
    public Guid? CourseId { get; init; }

    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Summary { get; init; } = string.Empty;

    [Required]
    [MaxLength(15000)]
    public string ScenarioMarkdown { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(Beginner|Intermediate|Advanced)$")]
    public string Difficulty { get; init; } = "Beginner";

    [Range(5, 600)]
    public int EstimatedMinutes { get; init; } = 30;

    public bool IsPublished { get; init; } = true;

    [Required]
    [MinLength(1)]
    public IReadOnlyCollection<CreateLabTaskRequest> Tasks { get; init; } = [];
}

public sealed class CompleteLabTaskRequest
{
    [MaxLength(256)]
    public string? Flag { get; init; }
}

public sealed record LabTaskCompletionResultDto(
    Guid LabId,
    Guid TaskId,
    bool TaskCompleted,
    bool LabCompleted,
    int CompletedTasksCount,
    int TotalTasksCount,
    int EarnedPoints,
    int TotalPoints,
    int ProgressPercentage);
