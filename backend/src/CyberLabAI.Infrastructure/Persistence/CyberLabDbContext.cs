using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using CyberLabAI.Infrastructure.Persistence.Converters;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Persistence;

/// <summary>
/// Entity Framework Core 10 database context for CyberLab AI (SQL Server + ASP.NET Core Identity).
/// </summary>
public sealed class CyberLabDbContext(DbContextOptions<CyberLabDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), ICyberLabDbContext
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<CourseEnrollment> CourseEnrollments => Set<CourseEnrollment>();
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<PracticeLab> PracticeLabs => Set<PracticeLab>();
    public DbSet<LabTask> LabTasks => Set<LabTask>();
    public DbSet<LabSession> LabSessions => Set<LabSession>();
    public DbSet<TutorConversation> TutorConversations => Set<TutorConversation>();
    public DbSet<TutorMessage> TutorMessages => Set<TutorMessage>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<LabSandboxInstance> LabSandboxInstances => Set<LabSandboxInstance>();
    public DbSet<LabSandboxCommand> LabSandboxCommands => Set<LabSandboxCommand>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>();

        configurationBuilder.Properties<DateTime?>()
            .HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(CyberLabDbContext).Assembly);
    }
}
