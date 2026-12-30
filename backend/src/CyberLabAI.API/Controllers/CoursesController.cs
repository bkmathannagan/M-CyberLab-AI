using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Common.Security;
using CyberLabAI.Application.Features.Courses.DTOs;
using CyberLabAI.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberLabAI.API.Controllers;

[ApiController]
[Route("api/v1/courses")]
[Authorize(Policy = AuthorizationPolicies.RequireAuthenticatedUser)]
public sealed class CoursesController(ICourseService courseService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<CourseListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCatalog(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] string? difficulty,
        [FromQuery] bool includeUnpublished = false,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var canViewUnpublished = includeUnpublished && IsStaff();
        var result = await courseService.GetCatalogAsync(
            userId,
            search,
            category,
            difficulty,
            canViewUnpublished,
            cancellationToken);

        return ToResult(result);
    }

    [HttpGet("{courseId:guid}")]
    [ProducesResponseType(typeof(CourseDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.GetByIdAsync(courseId, userId, IsStaff(), cancellationToken);
        return ToResult(result);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(typeof(CourseDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCourse(
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.CreateCourseAsync(userId, request, cancellationToken);
        return ToResult(result);
    }

    [HttpPut("{courseId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(typeof(CourseDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCourse(
        Guid courseId,
        [FromBody] UpdateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.UpdateCourseAsync(courseId, userId, IsAdmin(), request, cancellationToken);
        return ToResult(result);
    }

    [HttpDelete("{courseId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCourse(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.DeleteCourseAsync(courseId, userId, IsAdmin(), cancellationToken);
        return ToNoContentOrError(result);
    }

    [HttpPost("{courseId:guid}/lessons")]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddLesson(
        Guid courseId,
        [FromBody] CreateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.AddLessonAsync(courseId, userId, IsAdmin(), request, cancellationToken);
        return ToResult(result);
    }

    [HttpPut("{courseId:guid}/lessons/{lessonId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateLesson(
        Guid courseId,
        Guid lessonId,
        [FromBody] UpdateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.UpdateLessonAsync(courseId, lessonId, userId, IsAdmin(), request, cancellationToken);
        return ToResult(result);
    }

    [HttpDelete("{courseId:guid}/lessons/{lessonId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.RequireInstructor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteLesson(
        Guid courseId,
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.DeleteLessonAsync(courseId, lessonId, userId, IsAdmin(), cancellationToken);
        return ToNoContentOrError(result);
    }

    [HttpPost("{courseId:guid}/enroll")]
    [ProducesResponseType(typeof(EnrollmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(EnrollmentResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Enroll(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.EnrollAsync(courseId, userId, cancellationToken);
        return ToResult(result);
    }

    [HttpDelete("{courseId:guid}/enroll")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unenroll(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.UnenrollAsync(courseId, userId, cancellationToken);
        return ToNoContentOrError(result);
    }

    [HttpPut("{courseId:guid}/lessons/{lessonId:guid}/progress")]
    [ProducesResponseType(typeof(LessonProgressResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetLessonProgress(
        Guid courseId,
        Guid lessonId,
        [FromBody] UpdateLessonProgressRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await courseService.SetLessonCompletionAsync(
            courseId,
            lessonId,
            userId,
            request.IsCompleted,
            cancellationToken);

        return ToResult(result);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }

    private bool IsAdmin() =>
        User.IsInRole(SystemRoles.SuperAdmin) || User.IsInRole(SystemRoles.Admin);

    private bool IsStaff() =>
        IsAdmin() || User.IsInRole(SystemRoles.Instructor);

    private ObjectResult ToResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded || result.Data is null)
        {
            return StatusCode(result.StatusCode, new ProblemDetails
            {
                Status = result.StatusCode,
                Title = result.ErrorCode ?? "course_error",
                Detail = result.ErrorMessage ?? "Request failed."
            });
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    private IActionResult ToNoContentOrError(ServiceResult<bool> result)
    {
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new ProblemDetails
            {
                Status = result.StatusCode,
                Title = result.ErrorCode ?? "course_error",
                Detail = result.ErrorMessage ?? "Request failed."
            });
        }

        return NoContent();
    }
}
