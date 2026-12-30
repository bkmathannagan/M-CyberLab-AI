using CyberLabAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> builder)
    {
        builder.ToTable("Lessons");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.CourseId)
            .IsRequired();

        builder.Property(l => l.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(l => l.Summary)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(l => l.ContentMarkdown)
            .IsRequired();

        builder.Property(l => l.OrderIndex)
            .IsRequired();

        builder.Property(l => l.EstimatedMinutes)
            .IsRequired()
            .HasDefaultValue(15);

        builder.Property(l => l.IsPublished)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(l => l.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(l => l.CreatedBy)
            .HasMaxLength(128);

        builder.Property(l => l.UpdatedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(l => l.UpdatedBy)
            .HasMaxLength(128);

        builder.HasIndex(l => new { l.CourseId, l.OrderIndex })
            .HasDatabaseName("IX_Lessons_CourseId_OrderIndex");

        builder.HasMany(l => l.ProgressRecords)
            .WithOne(p => p.Lesson)
            .HasForeignKey(p => p.LessonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
