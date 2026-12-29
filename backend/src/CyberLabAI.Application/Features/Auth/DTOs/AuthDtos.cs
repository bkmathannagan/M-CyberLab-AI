using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Auth.DTOs;

public sealed class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(12)]
    [MaxLength(128)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; init; } = string.Empty;

    [MaxLength(150)]
    public string? DisplayName { get; init; }
}

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}

public sealed class RefreshTokenRequest
{
    /// <summary>
    /// Refresh token supplied in the JSON body for mobile clients.
    /// Web clients send the refresh token via HttpOnly cookie instead.
    /// </summary>
    [MaxLength(512)]
    public string? RefreshToken { get; init; }
}

public sealed class LogoutRequest
{
    [MaxLength(512)]
    public string? RefreshToken { get; init; }

    public bool RevokeAllSessions { get; init; }
}

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MaxLength(1024)]
    public string Token { get; init; } = string.Empty;

    [Required]
    [MinLength(12)]
    [MaxLength(128)]
    public string NewPassword { get; init; } = string.Empty;
}

public sealed class VerifyEmailRequest
{
    [Required]
    public Guid UserId { get; init; }

    [Required]
    [MaxLength(1024)]
    public string Token { get; init; } = string.Empty;
}

public sealed class ResendVerificationRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;
}

public sealed record AuthenticatedUserDto(
    Guid Id,
    string Email,
    bool EmailConfirmed,
    bool IsActive,
    string FirstName,
    string LastName,
    string? DisplayName,
    IReadOnlyCollection<string> Roles);

public sealed record AuthTokenEnvelope(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthenticatedUserDto User);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string? RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthenticatedUserDto User);

public sealed record MessageResponse(string Message);
