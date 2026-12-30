using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class PracticeLabConfiguration : IEntityTypeConfiguration<PracticeLab>
{
    public void Configure(EntityTypeBuilder<PracticeLab> builder)
    {
        builder.ToTable("PracticeLabs");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Title).HasMaxLength(200).IsRequired();
        builder.Property(l => l.Slug).HasMaxLength(220).IsRequired();
        builder.Property(l => l.Summary).HasMaxLength(500).IsRequired();
        builder.Property(l => l.ScenarioMarkdown).IsRequired();
        builder.Property(l => l.Category).HasMaxLength(100).IsRequired();
        builder.Property(l => l.Difficulty).HasMaxLength(32).IsRequired().HasDefaultValue("Beginner");
        builder.Property(l => l.EstimatedMinutes).IsRequired().HasDefaultValue(30);
        builder.Property(l => l.IsPublished).IsRequired().HasDefaultValue(true);

        builder.Property(l => l.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(l => l.CreatedBy).HasMaxLength(128);
        builder.Property(l => l.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(l => l.UpdatedBy).HasMaxLength(128);

        builder.HasIndex(l => l.Slug).IsUnique().HasDatabaseName("UX_PracticeLabs_Slug");
        builder.HasIndex(l => new { l.IsPublished, l.Difficulty }).HasDatabaseName("IX_PracticeLabs_IsPublished_Difficulty");

        builder.HasOne(l => l.Course)
            .WithMany()
            .HasForeignKey(l => l.CourseId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(l => l.InstructorId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(l => l.Tasks)
            .WithOne(t => t.PracticeLab)
            .HasForeignKey(t => t.PracticeLabId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(l => l.Sessions)
            .WithOne(s => s.PracticeLab)
            .HasForeignKey(s => s.PracticeLabId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class LabTaskConfiguration : IEntityTypeConfiguration<LabTask>
{
    public void Configure(EntityTypeBuilder<LabTask> builder)
    {
        builder.ToTable("LabTasks");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Instructions).HasMaxLength(2000).IsRequired();
        builder.Property(t => t.Hint).HasMaxLength(500);
        builder.Property(t => t.ExpectedFlagHash).HasMaxLength(128);
        builder.Property(t => t.Points).IsRequired().HasDefaultValue(25);
        builder.Property(t => t.OrderIndex).IsRequired();

        builder.Property(t => t.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(t => t.CreatedBy).HasMaxLength(128);
        builder.Property(t => t.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(t => t.UpdatedBy).HasMaxLength(128);

        builder.HasIndex(t => new { t.PracticeLabId, t.OrderIndex })
            .HasDatabaseName("IX_LabTasks_PracticeLabId_OrderIndex");
    }
}

public sealed class LabSessionConfiguration : IEntityTypeConfiguration<LabSession>
{
    public void Configure(EntityTypeBuilder<LabSession> builder)
    {
        builder.ToTable("LabSessions");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.StartedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(s => s.CompletedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(s => s.CompletedTaskIdsJson).HasMaxLength(4000).IsRequired().HasDefaultValue("[]");

        builder.Property(s => s.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(s => s.UpdatedBy).HasMaxLength(128);

        builder.HasIndex(s => new { s.UserId, s.PracticeLabId })
            .IsUnique()
            .HasDatabaseName("UX_LabSessions_UserId_PracticeLabId");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
