using CyberLabAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.UserId)
            .IsRequired();

        builder.Property(t => t.TokenHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(t => t.TokenFamilyId)
            .IsRequired();

        builder.Property(t => t.ExpiresAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(t => t.RevokedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(t => t.ReplacedByTokenHash)
            .HasMaxLength(128);

        builder.Property(t => t.RevocationReason)
            .HasMaxLength(256);

        builder.Property(t => t.CreatedByIp)
            .HasMaxLength(45);

        builder.Property(t => t.RevokedByIp)
            .HasMaxLength(45);

        builder.Property(t => t.UserAgent)
            .HasMaxLength(512);

        builder.Property(t => t.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(t => t.CreatedBy)
            .HasMaxLength(128);

        builder.Property(t => t.UpdatedAtUtc)
            .HasColumnType("datetime2(3)");

        builder.Property(t => t.UpdatedBy)
            .HasMaxLength(128);

        builder.HasIndex(t => t.TokenHash)
            .IsUnique()
            .HasDatabaseName("UX_RefreshTokens_TokenHash");

        builder.HasIndex(t => t.TokenFamilyId)
            .HasDatabaseName("IX_RefreshTokens_TokenFamilyId");

        builder.HasIndex(t => new { t.UserId, t.RevokedAtUtc, t.ExpiresAtUtc })
            .HasDatabaseName("IX_RefreshTokens_UserId_RevokedAtUtc_ExpiresAtUtc");

        builder.HasIndex(t => t.ExpiresAtUtc)
            .HasDatabaseName("IX_RefreshTokens_ExpiresAtUtc");
    }
}
