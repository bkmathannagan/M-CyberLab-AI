using CyberLabAI.Domain.Common;

namespace CyberLabAI.Domain.Entities;

public sealed class TutorConversation : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Topic { get; set; } = "General";
    public Guid? CourseId { get; set; }
    public Guid? PracticeLabId { get; set; }
    public DateTime LastMessageAtUtc { get; set; }

    public ICollection<TutorMessage> Messages { get; set; } = new List<TutorMessage>();
}

public sealed class TutorMessage : BaseEntity
{
    public Guid ConversationId { get; set; }
    public TutorConversation Conversation { get; set; } = null!;

    /// <summary>
    /// "user" or "assistant".
    /// </summary>
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
    public string ModelUsed { get; set; } = "cyberlab-mentor-v1";
    public DateTime SentAtUtc { get; set; }
}
