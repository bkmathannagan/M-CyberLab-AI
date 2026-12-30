using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

/// <summary>
/// Links a user to an enrolled Course and tracks enrollment/completion timestamps.
/// </summary>
public sealed class CourseEnrollment : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }
    public DateTime EnrolledAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? LastAccessedAtUtc { get; set; }

    public Course? Course { get; set; }
}
