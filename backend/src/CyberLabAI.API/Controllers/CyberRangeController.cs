using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Features.Labs.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/labs/{labId:guid}/sandbox")]
[Authorize]
public sealed class CyberRangeController(ICyberRangeService cyberRangeService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(LabSandboxInstanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetActive(Guid labId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await cyberRangeService.GetActiveSandboxAsync(labId, userId, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: "Not Found", detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return result.Data is null ? NoContent() : Ok(result.Data);
    }

    [HttpPost("start")]
    [ProducesResponseType(typeof(LabSandboxInstanceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(LabSandboxInstanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Start(Guid labId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await cyberRangeService.StartSandboxAsync(labId, userId, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(title: "Request Failed", detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return result.StatusCode == StatusCodes.Status201Created
            ? CreatedAtAction(nameof(GetActive), new { labId }, result.Data)
            : Ok(result.Data);
    }

    [HttpPost("exec")]
    [ProducesResponseType(typeof(ExecuteSandboxCommandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Execute(
        Guid labId,
        [FromBody] ExecuteSandboxCommandRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await cyberRangeService.ExecuteCommandAsync(labId, userId, request, cancellationToken);
        return result.Succeeded
            ? Ok(result.Data)
            : Problem(title: "Command Failed", detail: result.ErrorMessage, statusCode: result.StatusCode);
    }

    [HttpPost("stop")]
    [ProducesResponseType(typeof(LabSandboxInstanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Stop(Guid labId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await cyberRangeService.StopSandboxAsync(labId, userId, cancellationToken);
        return result.Succeeded
            ? Ok(result.Data)
            : Problem(title: "Not Found", detail: result.ErrorMessage, statusCode: result.StatusCode);
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
