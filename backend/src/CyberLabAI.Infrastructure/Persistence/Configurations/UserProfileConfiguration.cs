using CyberLabAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("UserProfiles");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId)
            .IsRequired();

        builder.Property(p => p.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.DisplayName)
            .HasMaxLength(150);

        builder.Property(p => p.Bio)
            .HasMaxLength(1000);

        builder.Property(p => p.AvatarUrl)
            .HasMaxLength(512);

        builder.Property(p => p.Organization)
            .HasMaxLength(200);

        builder.Property(p => p.JobTitle)
            .HasMaxLength(150);

        builder.Property(p => p.CountryCode)
            .HasMaxLength(2);

        builder.Property(p => p.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(p => p.CreatedBy)
            .HasMaxLength(128);

        builder.Property(p => p.UpdatedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(p => p.UpdatedBy)
            .HasMaxLength(128);

        builder.HasIndex(p => p.UserId)
            .IsUnique()
            .HasDatabaseName("UX_UserProfiles_UserId");

        builder.HasIndex(p => p.DisplayName)
            .HasDatabaseName("IX_UserProfiles_DisplayName");
    }
}
