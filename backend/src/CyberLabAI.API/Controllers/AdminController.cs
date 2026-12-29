using CyberLabAI.Application.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

/// <summary>
/// Protected administrative API entry point enforcing Admin/SuperAdmin role-based authorization.
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
public sealed class AdminController : ControllerBase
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
}
