using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Domain.Constants;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CyberLabAI.Infrastructure.Identity;

/// <summary>
/// Implements ASP.NET Core Identity + JWT authentication, rotating refresh tokens,
/// reuse detection, revocation, account status validation, and verification/reset foundations.
/// </summary>
public sealed partial class AuthService(
    UserManager<ApplicationUser> userManager,
    CyberLabDbContext dbContext,
    IJwtTokenService jwtTokenService,
    IDateTimeProvider dateTimeProvider,
    IEmailNotificationService emailNotificationService,
    ILogger<AuthService> logger) : IAuthService
{
    private const string GenericInvalidCredentialsMessage = "Invalid email or password.";
    private const string GenericAccountUnavailableMessage = "Account is inactive or temporarily locked.";
    private const string GenericInvalidRefreshMessage = "Session is invalid or expired. Please sign in again.";

    public async Task<ServiceResult<AuthTokenEnvelope>> RegisterAsync(
        RegisterRequest request,
        AuthRequestContext context,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            return ServiceResult<AuthTokenEnvelope>.Failure(
                statusCode: 409,
                errorCode: "registration_failed",
                errorMessage: "Unable to complete registration with the provided email.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            IsActive = true,
            EmailConfirmed = false
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

            return ServiceResult<AuthTokenEnvelope>.Failure(
                statusCode: 400,
                errorCode: "validation_failed",
                errorMessage: "Registration failed due to invalid account credentials.",
                validationErrors: errors);
        }

        var roleResult = await userManager.AddToRoleAsync(user, SystemRoles.PublicUser);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return ServiceResult<AuthTokenEnvelope>.Failure(
                statusCode: 500,
                errorCode: "role_assignment_failed",
                errorMessage: "Unable to complete registration at this time.");
        }

        var profile = new UserProfile
        {
            UserId = user.Id,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
                ? $"{request.FirstName.Trim()} {request.LastName.Trim()}".Trim()
                : request.DisplayName.Trim()
        };

        var preference = new UserPreference
        {
            UserId = user.Id
        };

        dbContext.UserProfiles.Add(profile);
        dbContext.UserPreferences.Add(preference);
        await dbContext.SaveChangesAsync(cancellationToken);

        var verificationToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await emailNotificationService.SendEmailVerificationAsync(
            user.Id,
            user.Email!,
            verificationToken,
            cancellationToken);

        var envelope = await IssueTokenPairAsync(user, profile, Guid.NewGuid(), context, cancellationToken);
        LogUserRegistered(logger, user.Id);

        return ServiceResult<AuthTokenEnvelope>.Success(envelope, statusCode: 201);
    }

    public async Task<ServiceResult<AuthTokenEnvelope>> LoginAsync(
        LoginRequest request,
        AuthRequestContext context,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return ServiceResult<AuthTokenEnvelope>.Failure(
                401,
                "invalid_credentials",
                GenericInvalidCredentialsMessage);
        }

        if (!user.IsActive || await userManager.IsLockedOutAsync(user))
        {
            return ServiceResult<AuthTokenEnvelope>.Failure(
                403,
                "account_unavailable",
                GenericAccountUnavailableMessage);
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            return ServiceResult<AuthTokenEnvelope>.Failure(
                401,
                "invalid_credentials",
                GenericInvalidCredentialsMessage);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAtUtc = dateTimeProvider.UtcNow;
        await userManager.UpdateAsync(user);

        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken);

        var envelope = await IssueTokenPairAsync(user, profile, Guid.NewGuid(), context, cancellationToken);
        LogUserLoggedIn(logger, user.Id);

        return ServiceResult<AuthTokenEnvelope>.Success(envelope);
    }

    public async Task<ServiceResult<AuthTokenEnvelope>> RefreshAsync(
        string rawRefreshToken,
        AuthRequestContext context,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return ServiceResult<AuthTokenEnvelope>.Failure(
                401,
                "invalid_refresh_token",
                GenericInvalidRefreshMessage);
        }

        var tokenHash = jwtTokenService.ComputeTokenHash(rawRefreshToken);
        var existingToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return ServiceResult<AuthTokenEnvelope>.Failure(
                401,
                "invalid_refresh_token",
                GenericInvalidRefreshMessage);
        }

        var utcNow = dateTimeProvider.UtcNow;

        if (existingToken.IsRevoked)
        {
            await RevokeTokenFamilyAsync(
                existingToken.TokenFamilyId,
                "Refresh token reuse detected",
                context.IpAddress,
                cancellationToken);

            LogRefreshTokenReuseDetected(logger, existingToken.UserId, existingToken.TokenFamilyId);

            return ServiceResult<AuthTokenEnvelope>.Failure(
                401,
                "refresh_token_reused",
                GenericInvalidRefreshMessage);
        }

        if (existingToken.IsExpired(utcNow))
        {
            return ServiceResult<AuthTokenEnvelope>.Failure(
                401,
                "refresh_token_expired",
                GenericInvalidRefreshMessage);
        }

        var user = await userManager.FindByIdAsync(existingToken.UserId.ToString());
        if (user is null || !user.IsActive || await userManager.IsLockedOutAsync(user))
        {
            existingToken.RevokedAtUtc = utcNow;
            existingToken.RevokedByIp = context.IpAddress;
            existingToken.RevocationReason = "Account inactive or locked";
            await dbContext.SaveChangesAsync(cancellationToken);

            return ServiceResult<AuthTokenEnvelope>.Failure(
                403,
                "account_unavailable",
                GenericAccountUnavailableMessage);
        }

        var generatedRefresh = jwtTokenService.GenerateRefreshToken();

        existingToken.RevokedAtUtc = utcNow;
        existingToken.RevokedByIp = context.IpAddress;
        existingToken.ReplacedByTokenHash = generatedRefresh.TokenHash;
        existingToken.RevocationReason = "Rotated";

        var rotatedToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = generatedRefresh.TokenHash,
            TokenFamilyId = existingToken.TokenFamilyId,
            ExpiresAtUtc = generatedRefresh.ExpiresAtUtc,
            CreatedByIp = context.IpAddress,
            UserAgent = Truncate(context.UserAgent, 512)
        };

        dbContext.RefreshTokens.Add(rotatedToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        var accessToken = jwtTokenService.GenerateAccessToken(user.Id, user.Email!, roles);

        var userDto = BuildAuthenticatedUserDto(user, profile, roles);
        var envelope = new AuthTokenEnvelope(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            generatedRefresh.RawToken,
            generatedRefresh.ExpiresAtUtc,
            userDto);

        return ServiceResult<AuthTokenEnvelope>.Success(envelope);
    }

    public async Task<ServiceResult<MessageResponse>> LogoutAsync(
        string? rawRefreshToken,
        Guid? authenticatedUserId,
        bool revokeAllSessions,
        AuthRequestContext context,
        CancellationToken cancellationToken = default)
    {
        var utcNow = dateTimeProvider.UtcNow;

        if (revokeAllSessions && authenticatedUserId.HasValue)
        {
            var activeTokens = await dbContext.RefreshTokens
                .Where(t => t.UserId == authenticatedUserId.Value && t.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAtUtc = utcNow;
                token.RevokedByIp = context.IpAddress;
                token.RevocationReason = "User logged out from all sessions";
            }

            if (activeTokens.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<MessageResponse>.Success(
                new MessageResponse("All active sessions have been revoked."));
        }

        if (!string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            var tokenHash = jwtTokenService.ComputeTokenHash(rawRefreshToken);
            var existingToken = await dbContext.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

            if (existingToken is not null && !existingToken.IsRevoked)
            {
                existingToken.RevokedAtUtc = utcNow;
                existingToken.RevokedByIp = context.IpAddress;
                existingToken.RevocationReason = "User logout";
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        return ServiceResult<MessageResponse>.Success(
            new MessageResponse("Logged out successfully."));
    }

    public async Task<ServiceResult<MessageResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        const string uniformResponse =
            "If an active account exists for that email address, password reset instructions have been queued.";

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && user.IsActive)
        {
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            await emailNotificationService.SendPasswordResetAsync(
                user.Email!,
                resetToken,
                cancellationToken);
        }

        return ServiceResult<MessageResponse>.Success(new MessageResponse(uniformResponse));
    }

    public async Task<ServiceResult<MessageResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        AuthRequestContext context,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            return ServiceResult<MessageResponse>.Failure(
                400,
                "password_reset_failed",
                "Invalid or expired password reset request.");
        }

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            return ServiceResult<MessageResponse>.Failure(
                400,
                "password_reset_failed",
                "Invalid or expired password reset request.");
        }

        var utcNow = dateTimeProvider.UtcNow;
        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = utcNow;
            token.RevokedByIp = context.IpAddress;
            token.RevocationReason = "Password reset";
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<MessageResponse>.Success(
            new MessageResponse("Password has been reset successfully."));
    }

    public async Task<ServiceResult<MessageResponse>> VerifyEmailAsync(
        VerifyEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || !user.IsActive)
        {
            return ServiceResult<MessageResponse>.Failure(
                400,
                "email_verification_failed",
                "Invalid or expired verification request.");
        }

        var result = await userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
        {
            return ServiceResult<MessageResponse>.Failure(
                400,
                "email_verification_failed",
                "Invalid or expired verification request.");
        }

        return ServiceResult<MessageResponse>.Success(
            new MessageResponse("Email verified successfully."));
    }

    public async Task<ServiceResult<MessageResponse>> ResendEmailVerificationAsync(
        ResendVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        const string uniformResponse =
            "If an unverified active account exists for that email address, verification instructions have been queued.";

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && user.IsActive && !user.EmailConfirmed)
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            await emailNotificationService.SendEmailVerificationAsync(
                user.Id,
                user.Email!,
                token,
                cancellationToken);
        }

        return ServiceResult<MessageResponse>.Success(new MessageResponse(uniformResponse));
    }

    private async Task<AuthTokenEnvelope> IssueTokenPairAsync(
        ApplicationUser user,
        UserProfile? profile,
        Guid tokenFamilyId,
        AuthRequestContext context,
        CancellationToken cancellationToken)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        var accessToken = jwtTokenService.GenerateAccessToken(user.Id, user.Email!, roles);
        var generatedRefresh = jwtTokenService.GenerateRefreshToken();

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = generatedRefresh.TokenHash,
            TokenFamilyId = tokenFamilyId,
            ExpiresAtUtc = generatedRefresh.ExpiresAtUtc,
            CreatedByIp = context.IpAddress,
            UserAgent = Truncate(context.UserAgent, 512)
        };

        dbContext.RefreshTokens.Add(refreshTokenEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthTokenEnvelope(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            generatedRefresh.RawToken,
            generatedRefresh.ExpiresAtUtc,
            BuildAuthenticatedUserDto(user, profile, roles));
    }

    private async Task RevokeTokenFamilyAsync(
        Guid tokenFamilyId,
        string reason,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var utcNow = dateTimeProvider.UtcNow;
        var familyTokens = await dbContext.RefreshTokens
            .Where(t => t.TokenFamilyId == tokenFamilyId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in familyTokens)
        {
            token.RevokedAtUtc = utcNow;
            token.RevokedByIp = ipAddress;
            token.RevocationReason = reason;
        }

        if (familyTokens.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static AuthenticatedUserDto BuildAuthenticatedUserDto(
        ApplicationUser user,
        UserProfile? profile,
        IReadOnlyCollection<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.EmailConfirmed,
            user.IsActive,
            profile?.FirstName ?? string.Empty,
            profile?.LastName ?? string.Empty,
            profile?.DisplayName,
            roles);

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Registered new user {UserId}.")]
    private static partial void LogUserRegistered(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} authenticated successfully.")]
    private static partial void LogUserLoggedIn(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Refresh token reuse detected for user {UserId}, token family {TokenFamilyId}. Revoked entire family.")]
    private static partial void LogRefreshTokenReuseDetected(ILogger logger, Guid userId, Guid tokenFamilyId);
}
