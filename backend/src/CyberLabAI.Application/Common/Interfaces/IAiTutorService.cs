using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Tutor.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IAiTutorService
{
    Task<IReadOnlyCollection<TutorConversationListItemDto>> GetConversationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TutorConversationDetailDto>> GetConversationByIdAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TutorConversationDetailDto>> CreateConversationAsync(
        Guid userId,
        CreateTutorConversationRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SendTutorMessageResponse>> SendMessageAsync(
        Guid conversationId,
        Guid userId,
        SendTutorMessageRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> DeleteConversationAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
