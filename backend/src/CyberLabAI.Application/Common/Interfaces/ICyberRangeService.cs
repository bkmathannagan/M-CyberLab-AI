using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Labs.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface ICyberRangeService
{
    Task<ServiceResult<LabSandboxInstanceDto?>> GetActiveSandboxAsync(
        Guid practiceLabId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<LabSandboxInstanceDto>> StartSandboxAsync(
        Guid practiceLabId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ExecuteSandboxCommandResponse>> ExecuteCommandAsync(
        Guid practiceLabId,
        Guid userId,
        ExecuteSandboxCommandRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<LabSandboxInstanceDto>> StopSandboxAsync(
        Guid practiceLabId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
