using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Labs.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IPracticeLabService
{
    Task<ServiceResult<IReadOnlyCollection<PracticeLabListItemDto>>> GetLabsAsync(
        Guid userId,
        string? difficulty,
        bool includeUnpublished,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PracticeLabDetailDto>> GetByIdAsync(
        Guid labId,
        Guid userId,
        bool isStaff,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PracticeLabDetailDto>> CreateLabAsync(
        Guid instructorId,
        CreatePracticeLabRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<PracticeLabDetailDto>> StartSessionAsync(
        Guid labId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<LabTaskCompletionResultDto>> CompleteTaskAsync(
        Guid labId,
        Guid taskId,
        Guid userId,
        CompleteLabTaskRequest request,
        CancellationToken cancellationToken = default);
}
