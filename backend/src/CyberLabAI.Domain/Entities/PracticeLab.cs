using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

public sealed class PracticeLab : BaseEntity
{
    public Guid? CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ScenarioMarkdown { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Difficulty { get; set; } = "Beginner";
    public int EstimatedMinutes { get; set; } = 30;
    public bool IsPublished { get; set; } = true;
    public Guid? InstructorId { get; set; }

    public Course? Course { get; set; }
    public ICollection<LabTask> Tasks { get; set; } = new List<LabTask>();
    public ICollection<LabSession> Sessions { get; set; } = new List<LabSession>();
}

public sealed class LabTask : BaseEntity
{
    public Guid PracticeLabId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public bool RequiresFlag { get; set; }
    public string? ExpectedFlagHash { get; set; }
    public int Points { get; set; } = 25;
    public int OrderIndex { get; set; }

    public PracticeLab? PracticeLab { get; set; }
}

public sealed class LabSession : BaseEntity
{
    public Guid PracticeLabId { get; set; }
    public Guid UserId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public bool IsCompleted { get; set; }
    public int EarnedPoints { get; set; }
    public string CompletedTaskIdsJson { get; set; } = "[]";

    public PracticeLab? PracticeLab { get; set; }
}
