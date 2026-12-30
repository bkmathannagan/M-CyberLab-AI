using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

/// <summary>
/// Tracks per-user completion status for an individual Lesson.
/// </summary>
public sealed class LessonProgress : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }
    public Guid LessonId { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public Lesson? Lesson { get; set; }
}
