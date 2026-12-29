using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Domain.Constants;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CyberLabAI.Infrastructure.Persistence;

/// <summary>
/// Applies EF Core migrations and idempotently seeds default CyberLab AI system roles.
/// </summary>
public sealed partial class CyberLabDbContextInitializer(
    CyberLabDbContext dbContext,
    RoleManager<ApplicationRole> roleManager,
    ILogger<CyberLabDbContextInitializer> logger) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        LogApplyingMigrations(logger);
        await dbContext.Database.MigrateAsync(cancellationToken);
        LogMigrationsApplied(logger);
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var (roleName, description) in SystemRoles.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var role = new ApplicationRole(roleName, description, isSystemRole: true);
            var result = await roleManager.CreateAsync(role);

            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
                throw new InvalidOperationException($"Failed to seed role '{roleName}': {errors}");
            }

            LogSeededRole(logger, roleName);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying pending EF Core migrations for CyberLabDbContext...")]
    private static partial void LogApplyingMigrations(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied successfully.")]
    private static partial void LogMigrationsApplied(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded system role '{RoleName}'.")]
    private static partial void LogSeededRole(ILogger logger, string roleName);
}
