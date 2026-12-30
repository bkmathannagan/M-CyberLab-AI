using System.Text.RegularExpressions;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Courses.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Courses;

public sealed partial class CourseService(
    CyberLabDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ICourseService
{
    public async Task<ServiceResult<IReadOnlyCollection<CourseListItemDto>>> GetCatalogAsync(
        Guid userId,
        string? search,
        string? category,
        string? difficulty,
        bool includeUnpublished,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Courses
            .AsNoTracking()
            .Include(c => c.Lessons)
            .AsQueryable();

        if (!includeUnpublished)
        {
            query = query.Where(c => c.IsPublished);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.Title.Contains(term) ||
                c.Summary.Contains(term) ||
                c.Category.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim();
            query = query.Where(c => c.Category == cat);
        }

        if (!string.IsNullOrWhiteSpace(difficulty))
        {
            var diff = difficulty.Trim();
            query = query.Where(c => c.Difficulty == diff);
        }

        var courses = await query
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var courseIds = courses.Select(c => c.Id).ToArray();

        var enrolledCourseIds = (await dbContext.CourseEnrollments
            .AsNoTracking()
            .Where(e => e.UserId == userId && courseIds.Contains(e.CourseId))
            .Select(e => e.CourseId)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var completedByCourse = await dbContext.LessonProgresses
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.IsCompleted && courseIds.Contains(p.CourseId))
            .GroupBy(p => p.CourseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseId, x => x.Count, cancellationToken);

        var items = courses.Select(course =>
        {
            var visibleLessonCount = includeUnpublished
                ? course.Lessons.Count
                : course.Lessons.Count(l => l.IsPublished);
            var completedCount = completedByCourse.GetValueOrDefault(course.Id, 0);
            var clampedCompleted = Math.Min(completedCount, visibleLessonCount);
            var progress = visibleLessonCount > 0
                ? (int)Math.Round(clampedCompleted * 100.0 / visibleLessonCount)
                : 0;

            return new CourseListItemDto(
                course.Id,
                course.Title,
                course.Slug,
                course.Summary,
                course.Category,
                course.Difficulty,
                course.EstimatedDurationMinutes,
                course.ThumbnailUrl,
                course.IsPublished,
                visibleLessonCount,
                enrolledCourseIds.Contains(course.Id),
                clampedCompleted,
                progress);
        }).ToArray();

        return ServiceResult<IReadOnlyCollection<CourseListItemDto>>.Success(items);
    }

    public async Task<ServiceResult<CourseDetailDto>> GetByIdAsync(
        Guid courseId,
        Guid userId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .AsNoTracking()
            .Include(c => c.Lessons)
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);

        if (course is null || (!course.IsPublished && !isStaff))
        {
            return ServiceResult<CourseDetailDto>.Failure(404, "course_not_found", "Course could not be found.");
        }

        var enrollment = await dbContext.CourseEnrollments
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.CourseId == courseId && e.UserId == userId, cancellationToken);

        var progressByLesson = await dbContext.LessonProgresses
            .AsNoTracking()
            .Where(p => p.CourseId == courseId && p.UserId == userId)
            .ToDictionaryAsync(p => p.LessonId, cancellationToken);

        var lessons = course.Lessons
            .Where(l => isStaff || l.IsPublished)
            .OrderBy(l => l.OrderIndex)
            .ThenBy(l => l.CreatedAtUtc)
            .Select(l =>
            {
                var prog = progressByLesson.GetValueOrDefault(l.Id);
                return new LessonDto(
                    l.Id,
                    l.CourseId,
                    l.Title,
                    l.Summary,
                    l.ContentMarkdown,
                    l.OrderIndex,
                    l.EstimatedMinutes,
                    l.IsPublished,
                    prog?.IsCompleted ?? false,
                    prog?.CompletedAtUtc);
            })
            .ToArray();

        var totalLessons = lessons.Length;
        var completedLessons = lessons.Count(l => l.IsCompleted);
        var progressPercentage = totalLessons > 0
            ? (int)Math.Round(completedLessons * 100.0 / totalLessons)
            : 0;

        var detail = new CourseDetailDto(
            course.Id,
            course.Title,
            course.Slug,
            course.Summary,
            course.Description,
            course.Category,
            course.Difficulty,
            course.EstimatedDurationMinutes,
            course.ThumbnailUrl,
            course.IsPublished,
            course.InstructorId,
            enrollment is not null,
            enrollment?.EnrolledAtUtc,
            enrollment?.CompletedAtUtc,
            completedLessons,
            totalLessons,
            progressPercentage,
            lessons);

        return ServiceResult<CourseDetailDto>.Success(detail);
    }

    public async Task<ServiceResult<CourseDetailDto>> CreateCourseAsync(
        Guid instructorId,
        CreateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var baseSlug = GenerateSlug(request.Title);
        var slug = await EnsureUniqueSlugAsync(baseSlug, null, cancellationToken);

        var course = new Course
        {
            Title = request.Title.Trim(),
            Slug = slug,
            Summary = request.Summary.Trim(),
            Description = request.Description.Trim(),
            Category = request.Category.Trim(),
            Difficulty = request.Difficulty.Trim(),
            EstimatedDurationMinutes = request.EstimatedDurationMinutes,
            ThumbnailUrl = request.ThumbnailUrl?.Trim(),
            IsPublished = request.IsPublished,
            InstructorId = instructorId
        };

        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync(cancellationToken);

        var detail = new CourseDetailDto(
            course.Id,
            course.Title,
            course.Slug,
            course.Summary,
            course.Description,
            course.Category,
            course.Difficulty,
            course.EstimatedDurationMinutes,
            course.ThumbnailUrl,
            course.IsPublished,
            course.InstructorId,
            false,
            null,
            null,
            0,
            0,
            0,
            []);

        return ServiceResult<CourseDetailDto>.Success(detail, statusCode: 201);
    }

    public async Task<ServiceResult<CourseDetailDto>> UpdateCourseAsync(
        Guid courseId,
        Guid actorUserId,
        bool isAdmin,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);

        if (course is null)
        {
            return ServiceResult<CourseDetailDto>.Failure(404, "course_not_found", "Course could not be found.");
        }

        if (!isAdmin && course.InstructorId != actorUserId)
        {
            return ServiceResult<CourseDetailDto>.Failure(403, "forbidden", "You do not have permission to modify this course.");
        }

        var trimmedTitle = request.Title.Trim();
        if (!string.Equals(course.Title, trimmedTitle, StringComparison.Ordinal))
        {
            course.Slug = await EnsureUniqueSlugAsync(GenerateSlug(trimmedTitle), course.Id, cancellationToken);
        }

        course.Title = trimmedTitle;
        course.Summary = request.Summary.Trim();
        course.Description = request.Description.Trim();
        course.Category = request.Category.Trim();
        course.Difficulty = request.Difficulty.Trim();
        course.EstimatedDurationMinutes = request.EstimatedDurationMinutes;
        course.ThumbnailUrl = request.ThumbnailUrl?.Trim();
        course.IsPublished = request.IsPublished;

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(course.Id, actorUserId, isStaff: true, cancellationToken);
    }

    public async Task<ServiceResult<bool>> DeleteCourseAsync(
        Guid courseId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);

        if (course is null)
        {
            return ServiceResult<bool>.Failure(404, "course_not_found", "Course could not be found.");
        }

        if (!isAdmin && course.InstructorId != actorUserId)
        {
            return ServiceResult<bool>.Failure(403, "forbidden", "You do not have permission to delete this course.");
        }

        // Remove progress records explicitly before deleting course (NoAction FK on CourseId)
        var progressRecords = await dbContext.LessonProgresses
            .Where(p => p.CourseId == courseId)
            .ToListAsync(cancellationToken);
        if (progressRecords.Count > 0)
        {
            dbContext.LessonProgresses.RemoveRange(progressRecords);
        }

        dbContext.Courses.Remove(course);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(true, statusCode: 204);
    }

    public async Task<ServiceResult<LessonDto>> AddLessonAsync(
        Guid courseId,
        Guid actorUserId,
        bool isAdmin,
        CreateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);

        if (course is null)
        {
            return ServiceResult<LessonDto>.Failure(404, "course_not_found", "Course could not be found.");
        }

        if (!isAdmin && course.InstructorId != actorUserId)
        {
            return ServiceResult<LessonDto>.Failure(403, "forbidden", "You do not have permission to add lessons to this course.");
        }

        var lesson = new Lesson
        {
            CourseId = courseId,
            Title = request.Title.Trim(),
            Summary = request.Summary.Trim(),
            ContentMarkdown = request.ContentMarkdown.Trim(),
            OrderIndex = request.OrderIndex,
            EstimatedMinutes = request.EstimatedMinutes,
            IsPublished = request.IsPublished
        };

        dbContext.Lessons.Add(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);

        var dto = new LessonDto(
            lesson.Id,
            lesson.CourseId,
            lesson.Title,
            lesson.Summary,
            lesson.ContentMarkdown,
            lesson.OrderIndex,
            lesson.EstimatedMinutes,
            lesson.IsPublished,
            false,
            null);

        return ServiceResult<LessonDto>.Success(dto, statusCode: 201);
    }

    public async Task<ServiceResult<LessonDto>> UpdateLessonAsync(
        Guid courseId,
        Guid lessonId,
        Guid actorUserId,
        bool isAdmin,
        UpdateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        var lesson = await dbContext.Lessons
            .Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId && l.CourseId == courseId, cancellationToken);

        if (lesson is null || lesson.Course is null)
        {
            return ServiceResult<LessonDto>.Failure(404, "lesson_not_found", "Lesson could not be found.");
        }

        if (!isAdmin && lesson.Course.InstructorId != actorUserId)
        {
            return ServiceResult<LessonDto>.Failure(403, "forbidden", "You do not have permission to update this lesson.");
        }

        lesson.Title = request.Title.Trim();
        lesson.Summary = request.Summary.Trim();
        lesson.ContentMarkdown = request.ContentMarkdown.Trim();
        lesson.OrderIndex = request.OrderIndex;
        lesson.EstimatedMinutes = request.EstimatedMinutes;
        lesson.IsPublished = request.IsPublished;

        await dbContext.SaveChangesAsync(cancellationToken);

        var progress = await dbContext.LessonProgresses
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.LessonId == lessonId && p.UserId == actorUserId, cancellationToken);

        var dto = new LessonDto(
            lesson.Id,
            lesson.CourseId,
            lesson.Title,
            lesson.Summary,
            lesson.ContentMarkdown,
            lesson.OrderIndex,
            lesson.EstimatedMinutes,
            lesson.IsPublished,
            progress?.IsCompleted ?? false,
            progress?.CompletedAtUtc);

        return ServiceResult<LessonDto>.Success(dto);
    }

    public async Task<ServiceResult<bool>> DeleteLessonAsync(
        Guid courseId,
        Guid lessonId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var lesson = await dbContext.Lessons
            .Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId && l.CourseId == courseId, cancellationToken);

        if (lesson is null || lesson.Course is null)
        {
            return ServiceResult<bool>.Failure(404, "lesson_not_found", "Lesson could not be found.");
        }

        if (!isAdmin && lesson.Course.InstructorId != actorUserId)
        {
            return ServiceResult<bool>.Failure(403, "forbidden", "You do not have permission to delete this lesson.");
        }

        dbContext.Lessons.Remove(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(true, statusCode: 204);
    }

    public async Task<ServiceResult<EnrollmentResponse>> EnrollAsync(
        Guid courseId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId && c.IsPublished, cancellationToken);

        if (course is null)
        {
            return ServiceResult<EnrollmentResponse>.Failure(404, "course_not_found", "Published course could not be found.");
        }

        var existing = await dbContext.CourseEnrollments
            .FirstOrDefaultAsync(e => e.CourseId == courseId && e.UserId == userId, cancellationToken);

        if (existing is not null)
        {
            return ServiceResult<EnrollmentResponse>.Success(
                new EnrollmentResponse(existing.CourseId, true, existing.EnrolledAtUtc, existing.CompletedAtUtc));
        }

        var utcNow = dateTimeProvider.UtcNow;
        var enrollment = new CourseEnrollment
        {
            UserId = userId,
            CourseId = courseId,
            EnrolledAtUtc = utcNow,
            LastAccessedAtUtc = utcNow
        };

        dbContext.CourseEnrollments.Add(enrollment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<EnrollmentResponse>.Success(
            new EnrollmentResponse(enrollment.CourseId, true, enrollment.EnrolledAtUtc, enrollment.CompletedAtUtc),
            statusCode: 201);
    }

    public async Task<ServiceResult<bool>> UnenrollAsync(
        Guid courseId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.CourseEnrollments
            .FirstOrDefaultAsync(e => e.CourseId == courseId && e.UserId == userId, cancellationToken);

        if (existing is null)
        {
            return ServiceResult<bool>.Failure(404, "enrollment_not_found", "Enrollment could not be found.");
        }

        var progress = await dbContext.LessonProgresses
            .Where(p => p.CourseId == courseId && p.UserId == userId)
            .ToListAsync(cancellationToken);

        if (progress.Count > 0)
        {
            dbContext.LessonProgresses.RemoveRange(progress);
        }

        dbContext.CourseEnrollments.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(true, statusCode: 204);
    }

    public async Task<ServiceResult<LessonProgressResponse>> SetLessonCompletionAsync(
        Guid courseId,
        Guid lessonId,
        Guid userId,
        bool isCompleted,
        CancellationToken cancellationToken = default)
    {
        var lesson = await dbContext.Lessons
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == lessonId && l.CourseId == courseId && l.IsPublished, cancellationToken);

        if (lesson is null)
        {
            return ServiceResult<LessonProgressResponse>.Failure(404, "lesson_not_found", "Lesson could not be found.");
        }

        var enrollment = await dbContext.CourseEnrollments
            .FirstOrDefaultAsync(e => e.CourseId == courseId && e.UserId == userId, cancellationToken);

        if (enrollment is null)
        {
            return ServiceResult<LessonProgressResponse>.Failure(
                400,
                "not_enrolled",
                "You must enroll in this course before tracking lesson progress.");
        }

        var utcNow = dateTimeProvider.UtcNow;
        var progress = await dbContext.LessonProgresses
            .FirstOrDefaultAsync(p => p.LessonId == lessonId && p.UserId == userId, cancellationToken);

        if (progress is null)
        {
            progress = new LessonProgress
            {
                UserId = userId,
                CourseId = courseId,
                LessonId = lessonId,
                IsCompleted = isCompleted,
                CompletedAtUtc = isCompleted ? utcNow : null
            };
            dbContext.LessonProgresses.Add(progress);
        }
        else
        {
            progress.IsCompleted = isCompleted;
            progress.CompletedAtUtc = isCompleted ? utcNow : null;
        }

        enrollment.LastAccessedAtUtc = utcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var totalPublishedLessons = await dbContext.Lessons
            .AsNoTracking()
            .CountAsync(l => l.CourseId == courseId && l.IsPublished, cancellationToken);

        var completedCount = await dbContext.LessonProgresses
            .AsNoTracking()
            .CountAsync(p => p.CourseId == courseId && p.UserId == userId && p.IsCompleted, cancellationToken);

        var clampedCompleted = Math.Min(completedCount, totalPublishedLessons);
        var courseCompleted = totalPublishedLessons > 0 && clampedCompleted >= totalPublishedLessons;

        enrollment.CompletedAtUtc = courseCompleted ? (enrollment.CompletedAtUtc ?? utcNow) : null;
        await dbContext.SaveChangesAsync(cancellationToken);

        var pct = totalPublishedLessons > 0
            ? (int)Math.Round(clampedCompleted * 100.0 / totalPublishedLessons)
            : 0;

        return ServiceResult<LessonProgressResponse>.Success(
            new LessonProgressResponse(
                courseId,
                lessonId,
                progress.IsCompleted,
                progress.CompletedAtUtc,
                clampedCompleted,
                totalPublishedLessons,
                pct,
                courseCompleted));
    }

    private async Task<string> EnsureUniqueSlugAsync(
        string baseSlug,
        Guid? excludeCourseId,
        CancellationToken cancellationToken)
    {
        var candidate = baseSlug;
        var suffix = 2;

        while (await dbContext.Courses.AnyAsync(
            c => c.Slug == candidate && (!excludeCourseId.HasValue || c.Id != excludeCourseId.Value),
            cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private static string GenerateSlug(string title)
    {
        var lower = title.Trim().ToLowerInvariant();
        var cleaned = SlugNonAlnumRegex().Replace(lower, "-").Trim('-');
        return string.IsNullOrWhiteSpace(cleaned) ? $"course-{Guid.NewGuid():N}"[..16] : cleaned;
    }

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.Compiled)]
    private static partial Regex SlugNonAlnumRegex();
}
