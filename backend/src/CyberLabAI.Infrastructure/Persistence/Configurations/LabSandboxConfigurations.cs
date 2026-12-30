using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberLabAI.Infrastructure.Persistence.Configurations;

public sealed class LabSandboxInstanceConfiguration : IEntityTypeConfiguration<LabSandboxInstance>
{
    public void Configure(EntityTypeBuilder<LabSandboxInstance> builder)
    {
        builder.ToTable("LabSandboxInstances");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasMaxLength(32).IsRequired();
        builder.Property(x => x.RuntimeMode).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Hostname).HasMaxLength(100).IsRequired();
        builder.Property(x => x.TargetIp).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ContainerId).HasMaxLength(128);
        builder.Property(x => x.StartedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.ExpiresAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.StoppedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PracticeLab)
            .WithMany()
            .HasForeignKey(x => x.PracticeLabId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Commands)
            .WithOne(x => x.SandboxInstance)
            .HasForeignKey(x => x.SandboxInstanceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.UserId, x.PracticeLabId, x.Status })
            .HasDatabaseName("IX_LabSandboxInstances_User_Lab_Status");
    }
}

public sealed class LabSandboxCommandConfiguration : IEntityTypeConfiguration<LabSandboxCommand>
{
    public void Configure(EntityTypeBuilder<LabSandboxCommand> builder)
    {
        builder.ToTable("LabSandboxCommands");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CommandText).HasMaxLength(500).IsRequired();
        builder.Property(x => x.OutputText).HasMaxLength(8000).IsRequired();
        builder.Property(x => x.ExecutedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.SandboxInstanceId, x.ExecutedAtUtc })
            .HasDatabaseName("IX_LabSandboxCommands_Instance_ExecutedAtUtc");
    }
}
