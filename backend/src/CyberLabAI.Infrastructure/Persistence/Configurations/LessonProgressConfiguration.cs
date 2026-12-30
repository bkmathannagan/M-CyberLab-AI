using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class LessonProgressConfiguration : IEntityTypeConfiguration<LessonProgress>
{
    public void Configure(EntityTypeBuilder<LessonProgress> builder)
    {
        builder.ToTable("LessonProgresses");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId)
            .IsRequired();

        builder.Property(p => p.CourseId)
            .IsRequired();

        builder.Property(p => p.LessonId)
            .IsRequired();

        builder.Property(p => p.IsCompleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(p => p.CompletedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(p => p.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(p => p.CreatedBy)
            .HasMaxLength(128);

        builder.Property(p => p.UpdatedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(p => p.UpdatedBy)
            .HasMaxLength(128);

        builder.HasIndex(p => new { p.UserId, p.LessonId })
            .IsUnique()
            .HasDatabaseName("UX_LessonProgresses_UserId_LessonId");

        builder.HasIndex(p => new { p.UserId, p.CourseId, p.IsCompleted })
            .HasDatabaseName("IX_LessonProgresses_UserId_CourseId_IsCompleted");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction avoids SQL Server multiple cascade paths (Courses -> Lessons -> LessonProgresses)
        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(p => p.CourseId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
