using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Dashboard.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IDashboardService
{
    Task<ServiceResult<DashboardSummaryResponse>> GetSummaryAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
