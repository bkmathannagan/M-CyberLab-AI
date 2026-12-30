using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class CourseEnrollmentConfiguration : IEntityTypeConfiguration<CourseEnrollment>
{
    public void Configure(EntityTypeBuilder<CourseEnrollment> builder)
    {
        builder.ToTable("CourseEnrollments");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.UserId)
            .IsRequired();

        builder.Property(e => e.CourseId)
            .IsRequired();

        builder.Property(e => e.EnrolledAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(e => e.CompletedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(e => e.LastAccessedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(e => e.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(e => e.CreatedBy)
            .HasMaxLength(128);

        builder.Property(e => e.UpdatedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(128);

        builder.HasIndex(e => new { e.UserId, e.CourseId })
            .IsUnique()
            .HasDatabaseName("UX_CourseEnrollments_UserId_CourseId");

        builder.HasIndex(e => e.UserId)
            .HasDatabaseName("IX_CourseEnrollments_UserId");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
