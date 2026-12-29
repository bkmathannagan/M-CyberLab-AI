using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Security;
using CyberLabAI.Application.Features.Dashboard.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize(Policy = AuthorizationPolicies.RequireAuthenticatedUser)]
public sealed class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(DashboardSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claim, out var userId))
        {
            return Unauthorized();
        }

        var result = await dashboardService.GetSummaryAsync(userId, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            return StatusCode(result.StatusCode, new ProblemDetails
            {
                Status = result.StatusCode,
                Title = result.ErrorCode ?? "dashboard_error",
                Detail = result.ErrorMessage
            });
        }

        return Ok(result.Data);
    }
}
