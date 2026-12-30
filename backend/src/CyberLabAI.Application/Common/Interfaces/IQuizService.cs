using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Quizzes.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IQuizService
{
    Task<ServiceResult<IReadOnlyCollection<QuizListItemDto>>> GetQuizzesAsync(
        Guid userId,
        string? difficulty,
        bool includeUnpublished,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<QuizDetailDto>> GetByIdAsync(
        Guid quizId,
        Guid userId,
        bool isStaff,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<QuizDetailDto>> CreateQuizAsync(
        Guid instructorId,
        CreateQuizRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<QuizAttemptResultDto>> SubmitAttemptAsync(
        Guid quizId,
        Guid userId,
        SubmitQuizAttemptRequest request,
        CancellationToken cancellationToken = default);
}
