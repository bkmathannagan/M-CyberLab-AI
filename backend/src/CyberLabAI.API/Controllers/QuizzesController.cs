using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Common.Security;
using CyberLabAI.Application.Features.Quizzes.DTOs;
using CyberLabAI.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/quizzes")]
[Authorize(Policy = AuthorizationPolicies.RequireAuthenticatedUser)]
public sealed class QuizzesController(IQuizService quizService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<QuizListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuizzes(
        [FromQuery] string? difficulty,
        [FromQuery] bool includeUnpublished = false,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await quizService.GetQuizzesAsync(
            userId,
            difficulty,
            includeUnpublished && IsStaff(),
            cancellationToken);

        return ToResult(result);
    }

    [HttpGet("{quizId:guid}")]
    [ProducesResponseType(typeof(QuizDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid quizId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await quizService.GetByIdAsync(quizId, userId, IsStaff(), cancellationToken);
        return ToResult(result);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(typeof(QuizDetailDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateQuiz(
        [FromBody] CreateQuizRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await quizService.CreateQuizAsync(userId, request, cancellationToken);
        return ToResult(result);
    }

    [HttpPost("{quizId:guid}/attempts")]
    [ProducesResponseType(typeof(QuizAttemptResultDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> SubmitAttempt(
        Guid quizId,
        [FromBody] SubmitQuizAttemptRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await quizService.SubmitAttemptAsync(quizId, userId, request, cancellationToken);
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
                Title = result.ErrorCode ?? "quiz_error",
                Detail = result.ErrorMessage ?? "Request failed."
            });
        }

        return StatusCode(result.StatusCode, result.Data);
    }
}
