using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Users.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IUserProfileService
{
    Task<ServiceResult<UserProfileResponse>> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserProfileResponse>> UpdateProfileAsync(
        Guid userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken = default);
}
