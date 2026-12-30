using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

/// <summary>
/// Represents an ordered lesson belonging to a Course.
/// </summary>
public sealed class Lesson : BaseEntity
{
    public Guid CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public int EstimatedMinutes { get; set; } = 15;
    public bool IsPublished { get; set; } = true;

    public Course? Course { get; set; }
    public ICollection<LessonProgress> ProgressRecords { get; set; } = new List<LessonProgress>();
}
