using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Slug)
            .HasMaxLength(220)
            .IsRequired();

        builder.Property(c => c.Summary)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(c => c.Description)
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(c => c.Category)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.Difficulty)
            .HasMaxLength(32)
            .IsRequired()
            .HasDefaultValue("Beginner");

        builder.Property(c => c.EstimatedDurationMinutes)
            .IsRequired();

        builder.Property(c => c.ThumbnailUrl)
            .HasMaxLength(512);

        builder.Property(c => c.IsPublished)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(c => c.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(c => c.CreatedBy)
            .HasMaxLength(128);

        builder.Property(c => c.UpdatedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(c => c.UpdatedBy)
            .HasMaxLength(128);

        builder.HasIndex(c => c.Slug)
            .IsUnique()
            .HasDatabaseName("UX_Courses_Slug");

        builder.HasIndex(c => new { c.IsPublished, c.Category, c.Difficulty })
            .HasDatabaseName("IX_Courses_IsPublished_Category_Difficulty");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.InstructorId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(c => c.Lessons)
            .WithOne(l => l.Course)
            .HasForeignKey(l => l.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Enrollments)
            .WithOne(e => e.Course)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
