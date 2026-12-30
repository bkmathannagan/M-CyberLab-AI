using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Security;
using CyberLabAI.Application.Features.Admin.DTOs;
using CyberLabAI.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

/// <summary>
/// Protected administrative API enforcing Admin/SuperAdmin role-based authorization.
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
public sealed class AdminController(IAdminManagementService adminService) : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult GetStatus()
    {
        return Ok(new
        {
            status = "Authorized",
            scope = "Admin",
            timestampUtc = DateTime.UtcNow
        });
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(AdminOverviewDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        var overview = await adminService.GetOverviewAsync(cancellationToken);
        return Ok(overview);
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(IReadOnlyCollection<AdminUserItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        CancellationToken cancellationToken)
    {
        var users = await adminService.GetUsersAsync(search, role, cancellationToken);
        return Ok(users);
    }

    [HttpPut("users/{userId:guid}/status")]
    [ProducesResponseType(typeof(AdminUserItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        Guid userId,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var actorUserId))
        {
            return Unauthorized();
        }

        var result = await adminService.UpdateUserStatusAsync(
            actorUserId,
            userId,
            request.IsActive,
            cancellationToken);

        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpPut("users/{userId:guid}/roles")]
    [ProducesResponseType(typeof(AdminUserItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserRoles(
        Guid userId,
        [FromBody] UpdateUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var actorUserId))
        {
            return Unauthorized();
        }

        var actorIsSuperAdmin = User.IsInRole(SystemRoles.SuperAdmin);
        var result = await adminService.UpdateUserRolesAsync(
            actorUserId,
            actorIsSuperAdmin,
            userId,
            request.Roles,
            cancellationToken);

        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(IReadOnlyCollection<AdminAuditLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var logs = await adminService.GetAuditLogsAsync(limit, cancellationToken);
        return Ok(logs);
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }

    private ObjectResult ToProblem(int statusCode, string? detail) =>
        Problem(
            title: statusCode switch
            {
                StatusCodes.Status403Forbidden => "Forbidden",
                StatusCodes.Status404NotFound => "Not Found",
                _ => "Request Failed"
            },
            detail: detail ?? "Unable to process administrative request.",
            statusCode: statusCode);
}
