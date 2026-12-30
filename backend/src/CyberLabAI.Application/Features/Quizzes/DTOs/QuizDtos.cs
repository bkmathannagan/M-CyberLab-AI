using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Quizzes.DTOs;

public sealed record QuizListItemDto(
    Guid Id,
    Guid? CourseId,
    string Title,
    string Description,
    string Category,
    string Difficulty,
    int PassingScorePercentage,
    int TimeLimitMinutes,
    int QuestionCount,
    int AttemptsCount,
    double? BestScorePercentage,
    bool HasPassed);

public sealed record QuizQuestionPublicDto(
    Guid Id,
    int OrderIndex,
    string Prompt,
    string OptionA,
    string OptionB,
    string OptionC,
    string OptionD);

public sealed record QuizAttemptSummaryDto(
    Guid Id,
    int CorrectAnswers,
    int TotalQuestions,
    double ScorePercentage,
    bool Passed,
    DateTime SubmittedAtUtc);

public sealed record QuizDetailDto(
    Guid Id,
    Guid? CourseId,
    string Title,
    string Description,
    string Category,
    string Difficulty,
    int PassingScorePercentage,
    int TimeLimitMinutes,
    IReadOnlyCollection<QuizQuestionPublicDto> Questions,
    IReadOnlyCollection<QuizAttemptSummaryDto> RecentAttempts);

public sealed class CreateQuizQuestionRequest
{
    [Required]
    [MaxLength(1000)]
    public string Prompt { get; init; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionA { get; init; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionB { get; init; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionC { get; init; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionD { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(A|B|C|D)$", ErrorMessage = "CorrectOption must be A, B, C, or D.")]
    public string CorrectOption { get; init; } = "A";

    [MaxLength(1000)]
    public string Explanation { get; init; } = string.Empty;

    [Range(1, 500)]
    public int OrderIndex { get; init; } = 1;
}

public sealed class CreateQuizRequest
{
    public Guid? CourseId { get; init; }

    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(Beginner|Intermediate|Advanced)$")]
    public string Difficulty { get; init; } = "Beginner";

    [Range(1, 100)]
    public int PassingScorePercentage { get; init; } = 70;

    [Range(1, 240)]
    public int TimeLimitMinutes { get; init; } = 15;

    public bool IsPublished { get; init; } = true;

    [Required]
    [MinLength(1)]
    public IReadOnlyCollection<CreateQuizQuestionRequest> Questions { get; init; } = [];
}

public sealed class SubmitQuizAnswerItem
{
    [Required]
    public Guid QuestionId { get; init; }

    [Required]
    [RegularExpression("^(A|B|C|D)$")]
    public string SelectedOption { get; init; } = "A";
}

public sealed class SubmitQuizAttemptRequest
{
    [Required]
    [MinLength(1)]
    public IReadOnlyCollection<SubmitQuizAnswerItem> Answers { get; init; } = [];
}

public sealed record QuestionReviewDto(
    Guid QuestionId,
    string SelectedOption,
    string CorrectOption,
    bool IsCorrect,
    string Explanation);

public sealed record QuizAttemptResultDto(
    Guid AttemptId,
    Guid QuizId,
    int CorrectAnswers,
    int TotalQuestions,
    double ScorePercentage,
    bool Passed,
    DateTime SubmittedAtUtc,
    IReadOnlyCollection<QuestionReviewDto> Review);
