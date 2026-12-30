using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Admin.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IAdminManagementService
{
    Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AdminUserItemDto>> GetUsersAsync(
        string? search,
        string? role,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminUserItemDto>> UpdateUserStatusAsync(
        Guid actorUserId,
        Guid targetUserId,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminUserItemDto>> UpdateUserRolesAsync(
        Guid actorUserId,
        bool actorIsSuperAdmin,
        Guid targetUserId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AdminAuditLogDto>> GetAuditLogsAsync(
        int limit = 50,
        CancellationToken cancellationToken = default);
}
