using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Features.Tutor.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/tutor")]
[Authorize]
public sealed class TutorController(IAiTutorService tutorService) : ControllerBase
{
    [HttpGet("conversations")]
    [ProducesResponseType(typeof(IReadOnlyCollection<TutorConversationListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConversations(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var list = await tutorService.GetConversationsAsync(userId, cancellationToken);
        return Ok(list);
    }

    [HttpGet("conversations/{conversationId:guid}")]
    [ProducesResponseType(typeof(TutorConversationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetConversation(Guid conversationId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await tutorService.GetConversationByIdAsync(conversationId, userId, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpPost("conversations")]
    [ProducesResponseType(typeof(TutorConversationDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateConversation(
        [FromBody] CreateTutorConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await tutorService.CreateConversationAsync(userId, request, cancellationToken);
        return result.Succeeded
            ? CreatedAtAction(nameof(GetConversation), new { conversationId = result.Data!.Id }, result.Data)
            : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpPost("conversations/{conversationId:guid}/messages")]
    [ProducesResponseType(typeof(SendTutorMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendMessage(
        Guid conversationId,
        [FromBody] SendTutorMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await tutorService.SendMessageAsync(conversationId, userId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpDelete("conversations/{conversationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteConversation(Guid conversationId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await tutorService.DeleteConversationAsync(conversationId, userId, cancellationToken);
        return result.Succeeded ? NoContent() : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }

    private ObjectResult ToProblem(int statusCode, string? detail) =>
        Problem(
            title: statusCode == StatusCodes.Status404NotFound ? "Not Found" : "Request Failed",
            detail: detail ?? "Unable to process tutor request.",
            statusCode: statusCode);
}
