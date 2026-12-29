using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Users.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Identity;

public sealed class UserProfileService(
    UserManager<ApplicationUser> userManager,
    CyberLabDbContext dbContext) : IUserProfileService
{
    public async Task<ServiceResult<UserProfileResponse>> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ServiceResult<UserProfileResponse>.Failure(
                404,
                "user_not_found",
                "User account could not be found.");
        }

        if (!user.IsActive)
        {
            return ServiceResult<UserProfileResponse>.Failure(
                403,
                "account_inactive",
                "Account is inactive.");
        }

        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToArray();

        return ServiceResult<UserProfileResponse>.Success(MapResponse(user, profile, roles));
    }

    public async Task<ServiceResult<UserProfileResponse>> UpdateProfileAsync(
        Guid userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ServiceResult<UserProfileResponse>.Failure(
                404,
                "user_not_found",
                "User account could not be found.");
        }

        if (!user.IsActive)
        {
            return ServiceResult<UserProfileResponse>.Failure(
                403,
                "account_inactive",
                "Account is inactive.");
        }

        var profile = await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken);

        if (profile is null)
        {
            profile = new UserProfile { UserId = user.Id };
            dbContext.UserProfiles.Add(profile);
        }

        profile.FirstName = request.FirstName.Trim();
        profile.LastName = request.LastName.Trim();
        profile.DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? $"{profile.FirstName} {profile.LastName}".Trim()
            : request.DisplayName.Trim();
        profile.Bio = request.Bio?.Trim();
        profile.AvatarUrl = request.AvatarUrl?.Trim();
        profile.Organization = request.Organization?.Trim();
        profile.JobTitle = request.JobTitle?.Trim();
        profile.CountryCode = request.CountryCode?.Trim().ToUpperInvariant();

        await dbContext.SaveChangesAsync(cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToArray();

        return ServiceResult<UserProfileResponse>.Success(MapResponse(user, profile, roles));
    }

    private static UserProfileResponse MapResponse(
        ApplicationUser user,
        UserProfile? profile,
        IReadOnlyCollection<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.EmailConfirmed,
            user.IsActive,
            roles,
            profile?.FirstName ?? string.Empty,
            profile?.LastName ?? string.Empty,
            profile?.DisplayName,
            profile?.Bio,
            profile?.AvatarUrl,
            profile?.Organization,
            profile?.JobTitle,
            profile?.CountryCode,
            profile?.CreatedAtUtc ?? user.CreatedAtUtc,
            profile?.UpdatedAtUtc ?? user.UpdatedAtUtc);
}
