using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class QuizConfiguration : IEntityTypeConfiguration<Quiz>
{
    public void Configure(EntityTypeBuilder<Quiz> builder)
    {
        builder.ToTable("Quizzes");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.Title).HasMaxLength(200).IsRequired();
        builder.Property(q => q.Description).HasMaxLength(1000).IsRequired();
        builder.Property(q => q.Category).HasMaxLength(100).IsRequired();
        builder.Property(q => q.Difficulty).HasMaxLength(32).IsRequired().HasDefaultValue("Beginner");
        builder.Property(q => q.PassingScorePercentage).IsRequired().HasDefaultValue(70);
        builder.Property(q => q.TimeLimitMinutes).IsRequired().HasDefaultValue(15);
        builder.Property(q => q.IsPublished).IsRequired().HasDefaultValue(true);

        builder.Property(q => q.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(q => q.CreatedBy).HasMaxLength(128);
        builder.Property(q => q.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(q => q.UpdatedBy).HasMaxLength(128);

        builder.HasIndex(q => new { q.IsPublished, q.Difficulty }).HasDatabaseName("IX_Quizzes_IsPublished_Difficulty");

        builder.HasOne(q => q.Course)
            .WithMany()
            .HasForeignKey(q => q.CourseId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(q => q.InstructorId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(q => q.Questions)
            .WithOne(qq => qq.Quiz)
            .HasForeignKey(qq => qq.QuizId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(q => q.Attempts)
            .WithOne(a => a.Quiz)
            .HasForeignKey(a => a.QuizId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuizQuestionConfiguration : IEntityTypeConfiguration<QuizQuestion>
{
    public void Configure(EntityTypeBuilder<QuizQuestion> builder)
    {
        builder.ToTable("QuizQuestions");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.Prompt).HasMaxLength(1000).IsRequired();
        builder.Property(q => q.OptionA).HasMaxLength(300).IsRequired();
        builder.Property(q => q.OptionB).HasMaxLength(300).IsRequired();
        builder.Property(q => q.OptionC).HasMaxLength(300).IsRequired();
        builder.Property(q => q.OptionD).HasMaxLength(300).IsRequired();
        builder.Property(q => q.CorrectOption).HasMaxLength(1).IsRequired();
        builder.Property(q => q.Explanation).HasMaxLength(1000).IsRequired();
        builder.Property(q => q.OrderIndex).IsRequired();

        builder.Property(q => q.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(q => q.CreatedBy).HasMaxLength(128);
        builder.Property(q => q.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(q => q.UpdatedBy).HasMaxLength(128);

        builder.HasIndex(q => new { q.QuizId, q.OrderIndex }).HasDatabaseName("IX_QuizQuestions_QuizId_OrderIndex");
    }
}

public sealed class QuizAttemptConfiguration : IEntityTypeConfiguration<QuizAttempt>
{
    public void Configure(EntityTypeBuilder<QuizAttempt> builder)
    {
        builder.ToTable("QuizAttempts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.SubmittedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(a => a.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(a => a.CreatedBy).HasMaxLength(128);
        builder.Property(a => a.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(a => a.UpdatedBy).HasMaxLength(128);

        builder.HasIndex(a => new { a.UserId, a.QuizId, a.SubmittedAtUtc })
            .HasDatabaseName("IX_QuizAttempts_UserId_QuizId_SubmittedAtUtc");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
