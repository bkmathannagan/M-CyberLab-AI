using System.Security.Claims;
using CyberLabAI.API.Security;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Auth.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.StrictPolicyName)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, BuildRequestContext(), cancellationToken);
        return ToAuthActionResult(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.StrictPolicyName)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, BuildRequestContext(), cancellationToken);
        return ToAuthActionResult(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.RefreshPolicyName)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        var isMobile = AuthCookieManager.IsMobileClient(Request);
        string? rawRefreshToken;

        if (isMobile)
        {
            rawRefreshToken = request?.RefreshToken;
        }
        else
        {
            if (!AuthCookieManager.ValidateCsrfToken(Request))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "CSRF Validation Failed",
                    Detail = "Invalid or missing CSRF token."
                });
            }

            Request.Cookies.TryGetValue(AuthCookieManager.RefreshTokenCookieName, out rawRefreshToken);
        }

        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            if (!isMobile)
            {
                AuthCookieManager.ClearAuthCookies(Response);
            }

            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "Session is invalid or expired. Please sign in again."
            });
        }

        var result = await authService.RefreshAsync(rawRefreshToken, BuildRequestContext(), cancellationToken);
        if (!result.Succeeded && !isMobile)
        {
            AuthCookieManager.ClearAuthCookies(Response);
        }

        return ToAuthActionResult(result);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.RefreshPolicyName)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest? request,
        CancellationToken cancellationToken)
    {
        var isMobile = AuthCookieManager.IsMobileClient(Request);
        string? rawRefreshToken = null;

        if (isMobile)
        {
            rawRefreshToken = request?.RefreshToken;
        }
        else
        {
            var hasRefreshCookie = Request.Cookies.TryGetValue(
                AuthCookieManager.RefreshTokenCookieName,
                out rawRefreshToken);

            if (hasRefreshCookie && !AuthCookieManager.ValidateCsrfToken(Request))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "CSRF Validation Failed",
                    Detail = "Invalid or missing CSRF token."
                });
            }
        }

        Guid? authenticatedUserId = null;
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(userIdClaim, out var parsedUserId))
        {
            authenticatedUserId = parsedUserId;
        }

        var result = await authService.LogoutAsync(
            rawRefreshToken,
            authenticatedUserId,
            request?.RevokeAllSessions ?? false,
            BuildRequestContext(),
            cancellationToken);

        if (!isMobile)
        {
            AuthCookieManager.ClearAuthCookies(Response);
        }

        return ToMessageActionResult(result);
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.StrictPolicyName)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.ForgotPasswordAsync(request, cancellationToken);
        return ToMessageActionResult(result);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.StrictPolicyName)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.ResetPasswordAsync(request, BuildRequestContext(), cancellationToken);
        return ToMessageActionResult(result);
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.StrictPolicyName)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.VerifyEmailAsync(request, cancellationToken);
        return ToMessageActionResult(result);
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.StrictPolicyName)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendVerification(
        [FromBody] ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.ResendEmailVerificationAsync(request, cancellationToken);
        return ToMessageActionResult(result);
    }

    private AuthRequestContext BuildRequestContext() =>
        new(
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString());

    private ObjectResult ToAuthActionResult(ServiceResult<AuthTokenEnvelope> result)
    {
        if (!result.Succeeded || result.Data is null)
        {
            return ToFailureResult(result);
        }

        var isMobile = AuthCookieManager.IsMobileClient(Request);
        if (!isMobile)
        {
            AuthCookieManager.SetAuthCookies(
                Response,
                result.Data.RefreshToken,
                result.Data.RefreshTokenExpiresAtUtc);
        }

        var response = new AuthResponse(
            result.Data.AccessToken,
            result.Data.AccessTokenExpiresAtUtc,
            isMobile ? result.Data.RefreshToken : null,
            result.Data.RefreshTokenExpiresAtUtc,
            result.Data.User);

        return StatusCode(result.StatusCode, response);
    }

    private ObjectResult ToMessageActionResult(ServiceResult<MessageResponse> result)
    {
        if (!result.Succeeded || result.Data is null)
        {
            return ToFailureResult(result);
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    private ObjectResult ToFailureResult<T>(ServiceResult<T> result)
    {
        var problem = new ProblemDetails
        {
            Status = result.StatusCode,
            Title = result.ErrorCode ?? "request_failed",
            Detail = result.ErrorMessage ?? "The request could not be completed."
        };

        if (result.ValidationErrors is not null && result.ValidationErrors.Count > 0)
        {
            problem.Extensions["errors"] = result.ValidationErrors;
        }

        return StatusCode(result.StatusCode, problem);
    }
}
