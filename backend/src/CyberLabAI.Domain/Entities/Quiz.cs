using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

public sealed class Quiz : BaseEntity
{
    public Guid? CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Difficulty { get; set; } = "Beginner";
    public int PassingScorePercentage { get; set; } = 70;
    public int TimeLimitMinutes { get; set; } = 15;
    public bool IsPublished { get; set; } = true;
    public Guid? InstructorId { get; set; }

    public Course? Course { get; set; }
    public ICollection<QuizQuestion> Questions { get; set; } = new List<QuizQuestion>();
    public ICollection<QuizAttempt> Attempts { get; set; } = new List<QuizAttempt>();
}

public sealed class QuizQuestion : BaseEntity
{
    public Guid QuizId { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public string OptionA { get; set; } = string.Empty;
    public string OptionB { get; set; } = string.Empty;
    public string OptionC { get; set; } = string.Empty;
    public string OptionD { get; set; } = string.Empty;
    public string CorrectOption { get; set; } = "A";
    public string Explanation { get; set; } = string.Empty;
    public int OrderIndex { get; set; }

    public Quiz? Quiz { get; set; }
}

public sealed class QuizAttempt : BaseEntity
{
    public Guid QuizId { get; set; }
    public Guid UserId { get; set; }
    public int CorrectAnswers { get; set; }
    public int TotalQuestions { get; set; }
    public double ScorePercentage { get; set; }
    public bool Passed { get; set; }
    public DateTime SubmittedAtUtc { get; set; }

    public Quiz? Quiz { get; set; }
}
