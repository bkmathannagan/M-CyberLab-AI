using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Common.Security;
using CyberLabAI.Application.Features.Labs.DTOs;
using CyberLabAI.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/labs")]
[Authorize(Policy = AuthorizationPolicies.RequireAuthenticatedUser)]
public sealed class LabsController(IPracticeLabService labService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<PracticeLabListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLabs(
        [FromQuery] string? difficulty,
        [FromQuery] bool includeUnpublished = false,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await labService.GetLabsAsync(
            userId,
            difficulty,
            includeUnpublished && IsStaff(),
            cancellationToken);

        return ToResult(result);
    }

    [HttpGet("{labId:guid}")]
    [ProducesResponseType(typeof(PracticeLabDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid labId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await labService.GetByIdAsync(labId, userId, IsStaff(), cancellationToken);
        return ToResult(result);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(typeof(PracticeLabDetailDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateLab(
        [FromBody] CreatePracticeLabRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await labService.CreateLabAsync(userId, request, cancellationToken);
        return ToResult(result);
    }

    [HttpPost("{labId:guid}/start")]
    [ProducesResponseType(typeof(PracticeLabDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(PracticeLabDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> StartSession(
        Guid labId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await labService.StartSessionAsync(labId, userId, cancellationToken);
        return ToResult(result);
    }

    [HttpPost("{labId:guid}/tasks/{taskId:guid}/complete")]
    [ProducesResponseType(typeof(LabTaskCompletionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteTask(
        Guid labId,
        Guid taskId,
        [FromBody] CompleteLabTaskRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await labService.CompleteTaskAsync(
            labId,
            taskId,
            userId,
            request ?? new CompleteLabTaskRequest(),
            cancellationToken);

        return ToResult(result);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private bool IsStaff() =>
        User.IsInRole(SystemRoles.SuperAdmin) ||
        User.IsInRole(SystemRoles.Admin) ||
        User.IsInRole(SystemRoles.Instructor);

    private ObjectResult ToResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded || result.Data is null)
        {
            return StatusCode(result.StatusCode, new ProblemDetails
            {
                Status = result.StatusCode,
                Title = result.ErrorCode ?? "lab_error",
                Detail = result.ErrorMessage ?? "Request failed."
            });
        }

        return StatusCode(result.StatusCode, result.Data);
    }
}
