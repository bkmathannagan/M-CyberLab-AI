using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Features.Achievements.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class AchievementsController(IAchievementsService achievementsService) : ControllerBase
{
    [HttpGet("achievements")]
    [Authorize]
    [ProducesResponseType(typeof(AchievementsSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAchievements(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var summary = await achievementsService.GetSummaryAsync(userId, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("certificates/verify/{verificationCode}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CertificateVerificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerifyCertificate(
        string verificationCode,
        CancellationToken cancellationToken)
    {
        var result = await achievementsService.VerifyCertificateAsync(verificationCode, cancellationToken);
        return result.Succeeded
            ? Ok(result.Data)
            : Problem(title: "Verification Failed", detail: result.ErrorMessage, statusCode: result.StatusCode);
    }

    [HttpGet("notifications")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyCollection<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var items = await achievementsService.GetNotificationsAsync(userId, cancellationToken);
        return Ok(items);
    }

    [HttpPut("notifications/{notificationId:guid}/read")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkNotificationRead(
        Guid notificationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await achievementsService.MarkNotificationReadAsync(userId, notificationId, cancellationToken);
        return result.Succeeded
            ? NoContent()
            : Problem(title: "Not Found", detail: result.ErrorMessage, statusCode: result.StatusCode);
    }

    [HttpPut("notifications/read-all")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var count = await achievementsService.MarkAllNotificationsReadAsync(userId, cancellationToken);
        return Ok(new { markedRead = count });
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
