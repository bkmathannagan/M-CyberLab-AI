using CyberLabAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Application.Common.Interfaces;

/// <summary>
/// Application-layer abstraction over CyberLabDbContext.
/// </summary>
public interface ICyberLabDbContext
{
    DbSet<UserProfile> UserProfiles { get; }
    DbSet<UserPreference> UserPreferences { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Course> Courses { get; }
    DbSet<Lesson> Lessons { get; }
    DbSet<CourseEnrollment> CourseEnrollments { get; }
    DbSet<LessonProgress> LessonProgresses { get; }
    DbSet<Quiz> Quizzes { get; }
    DbSet<QuizQuestion> QuizQuestions { get; }
    DbSet<QuizAttempt> QuizAttempts { get; }
    DbSet<PracticeLab> PracticeLabs { get; }
    DbSet<LabTask> LabTasks { get; }
    DbSet<LabSession> LabSessions { get; }
    DbSet<TutorConversation> TutorConversations { get; }
    DbSet<TutorMessage> TutorMessages { get; }
    DbSet<AdminAuditLog> AdminAuditLogs { get; }
    DbSet<Certificate> Certificates { get; }
    DbSet<UserNotification> UserNotifications { get; }
    DbSet<LabSandboxInstance> LabSandboxInstances { get; }
    DbSet<LabSandboxCommand> LabSandboxCommands { get; }
    DbSet<Organization> Organizations { get; }
    DbSet<OrganizationMember> OrganizationMembers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
