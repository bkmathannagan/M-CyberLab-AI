using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Organizations.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IOrganizationService
{
    Task<IReadOnlyCollection<OrganizationListItemDto>> GetMyOrganizationsAsync(
        Guid userId,
        bool isPlatformAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrganizationDetailDto>> GetOrganizationByIdAsync(
        Guid organizationId,
        Guid userId,
        bool isPlatformAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrganizationDetailDto>> CreateOrganizationAsync(
        Guid userId,
        CreateOrganizationRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrganizationDetailDto>> AddMemberAsync(
        Guid organizationId,
        Guid actorUserId,
        bool isPlatformAdmin,
        AddOrganizationMemberRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrganizationDetailDto>> RemoveMemberAsync(
        Guid organizationId,
        Guid actorUserId,
        bool isPlatformAdmin,
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<OrganizationDetailDto>> UpdatePlanAsync(
        Guid organizationId,
        Guid actorUserId,
        bool isPlatformAdmin,
        UpdateOrganizationPlanRequest request,
        CancellationToken cancellationToken = default);
}
