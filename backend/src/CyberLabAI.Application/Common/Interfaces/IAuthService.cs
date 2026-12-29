using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Auth.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public sealed record AuthRequestContext(string? IpAddress, string? UserAgent);

public interface IAuthService
{
    Task<ServiceResult<AuthTokenEnvelope>> RegisterAsync(
        RegisterRequest request,
        AuthRequestContext context,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AuthTokenEnvelope>> LoginAsync(
        LoginRequest request,
        AuthRequestContext context,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AuthTokenEnvelope>> RefreshAsync(
        string rawRefreshToken,
        AuthRequestContext context,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MessageResponse>> LogoutAsync(
        string? rawRefreshToken,
        Guid? authenticatedUserId,
        bool revokeAllSessions,
        AuthRequestContext context,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MessageResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MessageResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        AuthRequestContext context,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MessageResponse>> VerifyEmailAsync(
        VerifyEmailRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MessageResponse>> ResendEmailVerificationAsync(
        ResendVerificationRequest request,
        CancellationToken cancellationToken = default);
}
