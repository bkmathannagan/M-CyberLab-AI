using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Domain.Constants;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberLabAI.Infrastructure.Persistence;

/// <summary>
/// Applies EF Core migrations and idempotently seeds default CyberLab AI system roles
/// and (when enabled via configuration) one default user per role.
/// </summary>
public sealed partial class CyberLabDbContextInitializer(
    CyberLabDbContext dbContext,
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<SeedOptions> seedOptions,
    ILogger<CyberLabDbContextInitializer> logger) : IDatabaseInitializer
{
    private static readonly IReadOnlyList<(string Role, string Email, string FirstName, string LastName, string DisplayName)> DefaultUsers =
    [
        (SystemRoles.SuperAdmin, "superadmin@cyberlab.ai", "Super", "Admin", "CyberLab SuperAdmin"),
        (SystemRoles.Admin, "admin@cyberlab.ai", "Platform", "Admin", "CyberLab Admin"),
        (SystemRoles.Instructor, "instructor@cyberlab.ai", "Lead", "Instructor", "CyberLab Instructor"),
        (SystemRoles.Student, "student@cyberlab.ai", "Demo", "Student", "CyberLab Student"),
        (SystemRoles.Professional, "professional@cyberlab.ai", "Security", "Professional", "CyberLab Professional"),
        (SystemRoles.PublicUser, "public@cyberlab.ai", "Public", "Learner", "CyberLab PublicUser")
    ];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        LogApplyingMigrations(logger);
        await dbContext.Database.MigrateAsync(cancellationToken);
        LogMigrationsApplied(logger);
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        await SeedDefaultUsersAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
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

    private async Task SeedDefaultUsersAsync(CancellationToken cancellationToken)
    {
        var options = seedOptions.Value;
        if (!options.EnableDefaultUsers)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(options.DefaultUserPassword))
        {
            LogMissingSeedPassword(logger);
            return;
        }

        foreach (var (roleName, email, firstName, lastName, displayName) in DefaultUsers)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var createResult = await userManager.CreateAsync(user, options.DefaultUserPassword);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join("; ", createResult.Errors.Select(e => $"{e.Code}: {e.Description}"));
                    throw new InvalidOperationException($"Failed to seed default user '{email}': {errors}");
                }

                dbContext.UserProfiles.Add(new UserProfile
                {
                    UserId = user.Id,
                    FirstName = firstName,
                    LastName = lastName,
                    DisplayName = displayName,
                    Organization = "CyberLab AI"
                });

                dbContext.UserPreferences.Add(new UserPreference
                {
                    UserId = user.Id
                });

                await dbContext.SaveChangesAsync(cancellationToken);
                LogSeededUser(logger, email, roleName);
            }

            if (!await userManager.IsInRoleAsync(user, roleName))
            {
                var roleResult = await userManager.AddToRoleAsync(user, roleName);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => $"{e.Code}: {e.Description}"));
                    throw new InvalidOperationException(
                        $"Failed to assign role '{roleName}' to default user '{email}': {errors}");
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying pending EF Core migrations for CyberLabDbContext...")]
    private static partial void LogApplyingMigrations(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied successfully.")]
    private static partial void LogMigrationsApplied(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded system role '{RoleName}'.")]
    private static partial void LogSeededRole(ILogger logger, string roleName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded default user '{Email}' with role '{RoleName}'.")]
    private static partial void LogSeededUser(ILogger logger, string email, string roleName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Seed:EnableDefaultUsers is true, but Seed:DefaultUserPassword is not configured. Skipping default user seeding.")]
    private static partial void LogMissingSeedPassword(ILogger logger);
}
