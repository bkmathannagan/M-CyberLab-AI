using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Features.Organizations.DTOs;
using CyberLabAI.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/organizations")]
[Authorize]
public sealed class OrganizationsController(IOrganizationService organizationService) : ControllerBase
{
    [HttpGet("mine")]
    [ProducesResponseType(typeof(IReadOnlyCollection<OrganizationListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var list = await organizationService.GetMyOrganizationsAsync(userId, IsPlatformAdmin(), cancellationToken);
        return Ok(list);
    }

    [HttpGet("{organizationId:guid}")]
    [ProducesResponseType(typeof(OrganizationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid organizationId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await organizationService.GetOrganizationByIdAsync(organizationId, userId, IsPlatformAdmin(), cancellationToken);
        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpPost]
    [ProducesResponseType(typeof(OrganizationDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await organizationService.CreateOrganizationAsync(userId, request, cancellationToken);
        return result.Succeeded
            ? CreatedAtAction(nameof(GetById), new { organizationId = result.Data!.Id }, result.Data)
            : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpPost("{organizationId:guid}/members")]
    [ProducesResponseType(typeof(OrganizationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddMember(
        Guid organizationId,
        [FromBody] AddOrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await organizationService.AddMemberAsync(organizationId, userId, IsPlatformAdmin(), request, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpDelete("{organizationId:guid}/members/{memberUserId:guid}")]
    [ProducesResponseType(typeof(OrganizationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(
        Guid organizationId,
        Guid memberUserId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await organizationService.RemoveMemberAsync(organizationId, userId, IsPlatformAdmin(), memberUserId, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    [HttpPut("{organizationId:guid}/plan")]
    [ProducesResponseType(typeof(OrganizationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePlan(
        Guid organizationId,
        [FromBody] UpdateOrganizationPlanRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await organizationService.UpdatePlanAsync(organizationId, userId, IsPlatformAdmin(), request, cancellationToken);
        return result.Succeeded ? Ok(result.Data) : ToProblem(result.StatusCode, result.ErrorMessage);
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }

    private bool IsPlatformAdmin() =>
        User.IsInRole(SystemRoles.SuperAdmin) || User.IsInRole(SystemRoles.Admin);

    private ObjectResult ToProblem(int statusCode, string? detail) =>
        Problem(
            title: statusCode switch
            {
                StatusCodes.Status403Forbidden => "Forbidden",
                StatusCodes.Status404NotFound => "Not Found",
                StatusCodes.Status409Conflict => "Conflict",
                _ => "Request Failed"
            },
            detail: detail ?? "Unable to process organization request.",
            statusCode: statusCode);
}
