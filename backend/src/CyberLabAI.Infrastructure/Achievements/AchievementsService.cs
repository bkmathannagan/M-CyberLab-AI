using System.Globalization;
using System.Security.Cryptography;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Achievements.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Achievements;

public sealed class AchievementsService(
    CyberLabDbContext dbContext,
    IDateTimeProvider dateTime) : IAchievementsService
{
    public async Task<AchievementsSummaryDto> GetSummaryAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // Auto-issue any newly earned certificates for completed courses or labs
        await SyncCertificatesAndNotificationsAsync(userId, cancellationToken);

        var enrolledCoursesCount = await dbContext.CourseEnrollments
            .AsNoTracking()
            .CountAsync(e => e.UserId == userId, cancellationToken);

        var completedLessonsCount = await dbContext.LessonProgresses
            .AsNoTracking()
            .CountAsync(lp => lp.UserId == userId && lp.IsCompleted, cancellationToken);

        var passedQuizzesCount = await dbContext.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.Passed)
            .Select(a => a.QuizId)
            .Distinct()
            .CountAsync(cancellationToken);

        var completedLabSessions = await dbContext.LabSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.CompletedAtUtc != null)
            .ToListAsync(cancellationToken);

        var completedLabsCount = completedLabSessions.Count;
        var labPoints = completedLabSessions.Sum(s => s.EarnedPoints);

        var tutorConversationsCount = await dbContext.TutorConversations
            .AsNoTracking()
            .CountAsync(c => c.UserId == userId, cancellationToken);

        var totalPoints = (completedLessonsCount * 20) + (passedQuizzesCount * 50) + labPoints;

        var badges = new List<BadgeDto>
        {
            new("FIRST_ENROLL", "First Step", "Enroll in your first cybersecurity course.", enrolledCoursesCount >= 1, Math.Min(enrolledCoursesCount, 1), 1),
            new("LESSON_STREAK", "Knowledge Builder", "Complete at least 3 course lessons.", completedLessonsCount >= 3, Math.Min(completedLessonsCount, 3), 3),
            new("QUIZ_PASS", "Assessment Ace", "Pass at least 1 cybersecurity quiz.", passedQuizzesCount >= 1, Math.Min(passedQuizzesCount, 1), 1),
            new("LAB_DEFENDER", "Hands-On Defender", "Complete a Virtual Practice Lab with all flags verified.", completedLabsCount >= 1, Math.Min(completedLabsCount, 1), 1),
            new("AI_MENTEE", "AI Mentor Explorer", "Start a coaching session with CyberLab AI Tutor.", tutorConversationsCount >= 1, Math.Min(tutorConversationsCount, 1), 1),
        };

        var certificates = await dbContext.Certificates
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.IssuedAtUtc)
            .Select(c => new CertificateDto(
                c.Id,
                c.Title,
                c.RecipientName,
                c.VerificationCode,
                c.IssuedAtUtc,
                c.CourseId,
                c.PracticeLabId))
            .ToListAsync(cancellationToken);

        var leaderboard = await BuildLeaderboardAsync(cancellationToken);

        var unreadCount = await dbContext.UserNotifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

        return new AchievementsSummaryDto(
            totalPoints,
            badges.Count(b => b.Earned),
            badges.Count,
            badges,
            certificates,
            leaderboard,
            unreadCount);
    }

    public async Task<ServiceResult<CertificateVerificationDto>> VerifyCertificateAsync(
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(verificationCode))
        {
            return ServiceResult<CertificateVerificationDto>.Failure(400, "certificate.invalid_code", "Verification code is required.");
        }

        var normalized = verificationCode.Trim().ToUpperInvariant();
        var cert = await dbContext.Certificates
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.VerificationCode == normalized, cancellationToken);

        if (cert is null)
        {
            return ServiceResult<CertificateVerificationDto>.Failure(404, "certificate.not_found", "Certificate not found.");
        }

        return ServiceResult<CertificateVerificationDto>.Success(
            new CertificateVerificationDto(
                true,
                cert.VerificationCode,
                cert.Title,
                cert.RecipientName,
                cert.IssuedAtUtc));
    }

    public async Task<IReadOnlyCollection<NotificationDto>> GetNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.UserNotifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(50)
            .Select(n => new NotificationDto(
                n.Id,
                n.Title,
                n.Message,
                n.Category,
                n.IsRead,
                n.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<bool>> MarkNotificationReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await dbContext.UserNotifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, cancellationToken);

        if (notification is null)
        {
            return ServiceResult<bool>.Failure(404, "notification.not_found", "Notification not found.");
        }

        notification.IsRead = true;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Success(true);
    }

    public async Task<int> MarkAllNotificationsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var unread = await dbContext.UserNotifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var n in unread)
        {
            n.IsRead = true;
        }

        if (unread.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return unread.Count;
    }

    private async Task SyncCertificatesAndNotificationsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        var recipientName = profile is not null
            ? (!string.IsNullOrWhiteSpace(profile.DisplayName)
                ? profile.DisplayName
                : $"{profile.FirstName} {profile.LastName}".Trim())
            : "CyberLab Learner";

        var existingCerts = await dbContext.Certificates
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);

        var issuedCourseIds = existingCerts.Where(c => c.CourseId.HasValue).Select(c => c.CourseId!.Value).ToHashSet();
        var issuedLabIds = existingCerts.Where(c => c.PracticeLabId.HasValue).Select(c => c.PracticeLabId!.Value).ToHashSet();

        var completedCourses = await dbContext.CourseEnrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.UserId == userId && e.CompletedAtUtc != null)
            .ToListAsync(cancellationToken);

        var completedLabs = await dbContext.LabSessions
            .AsNoTracking()
            .Include(s => s.PracticeLab)
            .Where(s => s.UserId == userId && s.CompletedAtUtc != null)
            .ToListAsync(cancellationToken);

        var changed = false;
        var now = dateTime.UtcNow;

        foreach (var enrollment in completedCourses)
        {
            if (issuedCourseIds.Contains(enrollment.CourseId))
            {
                continue;
            }

            var code = GenerateVerificationCode(now);
            dbContext.Certificates.Add(new Certificate
            {
                UserId = userId,
                CourseId = enrollment.CourseId,
                Title = $"Course Completion: {enrollment.Course.Title}",
                RecipientName = recipientName,
                VerificationCode = code,
                IssuedAtUtc = enrollment.CompletedAtUtc ?? now
            });

            dbContext.UserNotifications.Add(new UserNotification
            {
                UserId = userId,
                Title = "Course Certificate Issued!",
                Message = $"You earned a verifiable certificate ({code}) for completing {enrollment.Course.Title}.",
                Category = "Certificate",
                IsRead = false
            });
            changed = true;
        }

        foreach (var session in completedLabs)
        {
            if (issuedLabIds.Contains(session.PracticeLabId))
            {
                continue;
            }

            var code = GenerateVerificationCode(now);
            dbContext.Certificates.Add(new Certificate
            {
                UserId = userId,
                PracticeLabId = session.PracticeLabId,
                Title = $"Practice Lab Mastery: {session.PracticeLab.Title}",
                RecipientName = recipientName,
                VerificationCode = code,
                IssuedAtUtc = session.CompletedAtUtc ?? now
            });

            dbContext.UserNotifications.Add(new UserNotification
            {
                UserId = userId,
                Title = "Practice Lab Certificate Issued!",
                Message = $"You earned a verifiable certificate ({code}) for mastering {session.PracticeLab.Title}.",
                Category = "Certificate",
                IsRead = false
            });
            changed = true;
        }

        if (changed)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<IReadOnlyCollection<LeaderboardEntryDto>> BuildLeaderboardAsync(CancellationToken cancellationToken)
    {
        var profiles = await dbContext.UserProfiles
            .AsNoTracking()
            .Select(p => new
            {
                p.UserId,
                Name = !string.IsNullOrWhiteSpace(p.DisplayName) ? p.DisplayName : (p.FirstName + " " + p.LastName)
            })
            .ToListAsync(cancellationToken);

        var lessonCounts = await dbContext.LessonProgresses
            .AsNoTracking()
            .Where(lp => lp.IsCompleted)
            .GroupBy(lp => lp.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var passedQuizPairs = await dbContext.QuizAttempts
            .AsNoTracking()
            .Where(a => a.Passed)
            .Select(a => new { a.UserId, a.QuizId })
            .Distinct()
            .ToListAsync(cancellationToken);

        var quizCounts = passedQuizPairs
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Count());

        var labStats = await dbContext.LabSessions
            .AsNoTracking()
            .Where(s => s.CompletedAtUtc != null)
            .GroupBy(s => s.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count(), Points = g.Sum(x => x.EarnedPoints) })
            .ToDictionaryAsync(x => x.UserId, x => (x.Count, x.Points), cancellationToken);

        var ranked = profiles
            .Select(p =>
            {
                var lessons = lessonCounts.GetValueOrDefault(p.UserId, 0);
                var quizzes = quizCounts.GetValueOrDefault(p.UserId, 0);
                var (labs, labPts) = labStats.GetValueOrDefault(p.UserId, (0, 0));
                var totalPoints = (lessons * 20) + (quizzes * 50) + labPts;
                return new
                {
                    DisplayName = string.IsNullOrWhiteSpace(p.Name) ? "CyberLab Learner" : p.Name.Trim(),
                    TotalPoints = totalPoints,
                    CompletedLabs = labs,
                    PassedQuizzes = quizzes,
                    CompletedLessons = lessons
                };
            })
            .Where(x => x.TotalPoints > 0)
            .OrderByDescending(x => x.TotalPoints)
            .ThenByDescending(x => x.CompletedLabs)
            .Take(10)
            .Select((x, idx) => new LeaderboardEntryDto(
                idx + 1,
                x.DisplayName,
                x.TotalPoints,
                x.CompletedLabs,
                x.PassedQuizzes,
                x.CompletedLessons))
            .ToList();

        return ranked;
    }

    private static string GenerateVerificationCode(DateTime utcNow)
    {
        Span<byte> bytes = stackalloc byte[4];
        RandomNumberGenerator.Fill(bytes);
        var suffix = Convert.ToHexString(bytes);
        return string.Create(CultureInfo.InvariantCulture, $"CLAB-{utcNow.Year}-{suffix}");
    }
}
