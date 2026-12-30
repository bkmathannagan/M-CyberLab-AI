using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Courses.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface ICourseService
{
    Task<ServiceResult<IReadOnlyCollection<CourseListItemDto>>> GetCatalogAsync(
        Guid userId,
        string? search,
        string? category,
        string? difficulty,
        bool includeUnpublished,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<CourseDetailDto>> GetByIdAsync(
        Guid courseId,
        Guid userId,
        bool isStaff,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<CourseDetailDto>> CreateCourseAsync(
        Guid instructorId,
        CreateCourseRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<CourseDetailDto>> UpdateCourseAsync(
        Guid courseId,
        Guid actorUserId,
        bool isAdmin,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> DeleteCourseAsync(
        Guid courseId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<LessonDto>> AddLessonAsync(
        Guid courseId,
        Guid actorUserId,
        bool isAdmin,
        CreateLessonRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<LessonDto>> UpdateLessonAsync(
        Guid courseId,
        Guid lessonId,
        Guid actorUserId,
        bool isAdmin,
        UpdateLessonRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> DeleteLessonAsync(
        Guid courseId,
        Guid lessonId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<EnrollmentResponse>> EnrollAsync(
        Guid courseId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> UnenrollAsync(
        Guid courseId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<LessonProgressResponse>> SetLessonCompletionAsync(
        Guid courseId,
        Guid lessonId,
        Guid userId,
        bool isCompleted,
        CancellationToken cancellationToken = default);
}
