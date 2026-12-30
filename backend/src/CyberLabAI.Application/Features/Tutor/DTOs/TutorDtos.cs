using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Tutor.DTOs;

public sealed record TutorConversationListItemDto(
    Guid Id,
    string Title,
    string Topic,
    Guid? CourseId,
    Guid? PracticeLabId,
    int MessageCount,
    DateTime LastMessageAtUtc,
    DateTime CreatedAtUtc);

public sealed record TutorMessageDto(
    Guid Id,
    string Role,
    string Content,
    string ModelUsed,
    DateTime SentAtUtc);

public sealed record TutorConversationDetailDto(
    Guid Id,
    string Title,
    string Topic,
    Guid? CourseId,
    Guid? PracticeLabId,
    DateTime LastMessageAtUtc,
    IReadOnlyCollection<TutorMessageDto> Messages);

public sealed class CreateTutorConversationRequest
{
    [MaxLength(200)]
    public string? Title { get; init; }

    [MaxLength(100)]
    public string Topic { get; init; } = "General";

    public Guid? CourseId { get; init; }
    public Guid? PracticeLabId { get; init; }

    [MaxLength(4000)]
    public string? InitialPrompt { get; init; }
}

public sealed class SendTutorMessageRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(4000)]
    public string Content { get; init; } = string.Empty;
}

public sealed record SendTutorMessageResponse(
    Guid ConversationId,
    TutorMessageDto UserMessage,
    TutorMessageDto AssistantMessage);
