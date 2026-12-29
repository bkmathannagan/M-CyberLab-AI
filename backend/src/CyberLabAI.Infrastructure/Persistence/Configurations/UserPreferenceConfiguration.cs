using CyberLabAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class UserPreferenceConfiguration : IEntityTypeConfiguration<UserPreference>
{
    public void Configure(EntityTypeBuilder<UserPreference> builder)
    {
        builder.ToTable("UserPreferences");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId)
            .IsRequired();

        builder.Property(p => p.Theme)
            .HasMaxLength(32)
            .IsRequired()
            .HasDefaultValue("system");

        builder.Property(p => p.Language)
            .HasMaxLength(16)
            .IsRequired()
            .HasDefaultValue("en-US");

        builder.Property(p => p.TimeZoneId)
            .HasMaxLength(64)
            .IsRequired()
            .HasDefaultValue("UTC");

        builder.Property(p => p.EmailNotificationsEnabled)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(p => p.PushNotificationsEnabled)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(p => p.SecurityAlertsEnabled)
            .IsRequired()
            .HasDefaultValue(true);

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
            .HasDatabaseName("UX_UserPreferences_UserId");
    }
}
