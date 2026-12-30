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
/// Applies EF Core migrations and idempotently seeds default CyberLab AI system roles,
/// starter cybersecurity courses, and (when enabled via configuration) one default user per role.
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

    private static readonly SemaphoreSlim InitLock = new(1, 1);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await InitLock.WaitAsync(cancellationToken);
        try
        {
            LogApplyingMigrations(logger);
            await dbContext.Database.MigrateAsync(cancellationToken);
            LogMigrationsApplied(logger);
        }
        finally
        {
            InitLock.Release();
        }
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await InitLock.WaitAsync(cancellationToken);
        try
        {
            await SeedRolesAsync();
            await SeedDefaultUsersAsync(cancellationToken);
            await SeedStarterCoursesAsync(cancellationToken);
        }
        finally
        {
            InitLock.Release();
        }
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

    private async Task SeedStarterCoursesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Courses.AnyAsync(cancellationToken))
        {
            return;
        }

        var instructor = await userManager.FindByEmailAsync("instructor@cyberlab.ai");

        var starterCourses = new List<Course>
        {
            new()
            {
                Title = "Network Security Fundamentals",
                Slug = "network-security-fundamentals",
                Summary = "Master TCP/IP defense, perimeter firewalls, segmentation, and live packet inspection.",
                Description = "Build a rock-solid foundation in network defense. Learn how packets traverse enterprise networks, how attackers map exposed services, and how defenders engineer layered perimeter and micro-segmentation controls.",
                Category = "Network Security",
                Difficulty = "Beginner",
                EstimatedDurationMinutes = 90,
                IsPublished = true,
                InstructorId = instructor?.Id,
                Lessons =
                [
                    new Lesson
                    {
                        Title = "OSI Model & TCP/IP Threat Surface",
                        Summary = "Map common network attacks to OSI and TCP/IP layers.",
                        OrderIndex = 1,
                        EstimatedMinutes = 25,
                        IsPublished = true,
                        ContentMarkdown = "# OSI Model & TCP/IP Threat Surface\n\nEvery network defense begins with understanding how traffic moves across layers.\n\n- **Layer 2 (Data Link):** ARP spoofing, MAC flooding, VLAN hopping.\n- **Layer 3 (Network):** IP spoofing, ICMP reconnaissance, route hijacking.\n- **Layer 4 (Transport):** SYN floods, TCP session hijacking, port scanning.\n- **Layer 7 (Application):** DNS tunneling, HTTP smuggling, credential stuffing.\n\n**Key Takeaway:** Always pair perimeter filtering with encrypted transport (TLS 1.3) and host-level verification."
                    },
                    new Lesson
                    {
                        Title = "Firewalls, NAT & Zero-Trust Segmentation",
                        Summary = "Design deny-by-default firewall policies and segmented zones.",
                        OrderIndex = 2,
                        EstimatedMinutes = 30,
                        IsPublished = true,
                        ContentMarkdown = "# Firewalls, NAT & Zero-Trust Segmentation\n\nFlat networks allow lateral movement after a single foothold.\n\n1. Start with a **default-deny** egress and ingress posture.\n2. Isolate management interfaces, databases, and public web tiers into dedicated subnets.\n3. Enforce stateful inspection and log dropped packets for anomaly detection."
                    },
                    new Lesson
                    {
                        Title = "Packet Analysis & Anomaly Triage",
                        Summary = "Inspect suspicious handshakes, beacons, and DNS exfiltration patterns.",
                        OrderIndex = 3,
                        EstimatedMinutes = 35,
                        IsPublished = true,
                        ContentMarkdown = "# Packet Analysis & Anomaly Triage\n\nPacket captures reveal ground truth when endpoint logs are tampered with.\n\n- Filter for abnormal TCP RST/SYN ratios to spot horizontal port scans.\n- Inspect long, high-entropy DNS subdomains for command-and-control (C2) beacons.\n- Validate TLS SNI and certificate issuers against approved baselines."
                    }
                ]
            },
            new()
            {
                Title = "OWASP Top 10 & Web Application Defense",
                Slug = "owasp-top-10-web-application-defense",
                Summary = "Eliminate injection, broken access control, XSS, and CSRF in modern web APIs and SPAs.",
                Description = "Hands-on defensive engineering course covering the highest-impact web vulnerabilities in ASP.NET Core, React, and RESTful APIs with concrete remediation patterns.",
                Category = "Application Security",
                Difficulty = "Intermediate",
                EstimatedDurationMinutes = 120,
                IsPublished = true,
                InstructorId = instructor?.Id,
                Lessons =
                [
                    new Lesson
                    {
                        Title = "Injection Prevention & Parameterized Data Access",
                        Summary = "Stop SQL, command, and template injection using parameterized queries and strict validation.",
                        OrderIndex = 1,
                        EstimatedMinutes = 35,
                        IsPublished = true,
                        ContentMarkdown = "# Injection Prevention\n\nUntrusted input must never be concatenated into executable queries or shell commands.\n\n- Use **parameterized queries** (EF Core LINQ / `SqlParameter`).\n- Validate input length, format, and allow-listed enums at API boundaries.\n- Apply least-privilege database accounts so application queries cannot alter schema."
                    },
                    new Lesson
                    {
                        Title = "Broken Access Control & JWT Hardening",
                        Summary = "Enforce server-side role/ownership checks and short-lived rotating tokens.",
                        OrderIndex = 2,
                        EstimatedMinutes = 40,
                        IsPublished = true,
                        ContentMarkdown = "# Broken Access Control & JWT Hardening\n\nClient-side UI hiding is never authorization.\n\n- Enforce `[Authorize]` policies on every server endpoint.\n- Verify resource ownership on every `GET`/`PUT`/`DELETE`.\n- Use short-lived JWT access tokens paired with rotating, hashed refresh tokens and family revocation on reuse."
                    },
                    new Lesson
                    {
                        Title = "XSS & CSRF Defense in Modern SPAs",
                        Summary = "Combine HttpOnly SameSite cookies, double-submit CSRF tokens, and strict CSP.",
                        OrderIndex = 3,
                        EstimatedMinutes = 45,
                        IsPublished = true,
                        ContentMarkdown = "# XSS & CSRF Defense in Modern SPAs\n\n- Never store refresh tokens in `localStorage`.\n- Store browser refresh tokens in `__Host-` `HttpOnly; Secure; SameSite=Strict` cookies.\n- Validate a constant-time double-submit `X-CSRF-TOKEN` header on cookie-authenticated mutations."
                    }
                ]
            },
            new()
            {
                Title = "Cloud & Identity Zero-Trust Architecture",
                Slug = "cloud-identity-zero-trust-architecture",
                Summary = "Architect resilient cloud identities, least-privilege IAM, and automated secret rotation.",
                Description = "Designed for security engineers and architects securing multi-tier cloud workloads. Covers identity federation, short-lived credentials, audit logging, and defense-in-depth.",
                Category = "Cloud Security",
                Difficulty = "Advanced",
                EstimatedDurationMinutes = 135,
                IsPublished = true,
                InstructorId = instructor?.Id,
                Lessons =
                [
                    new Lesson
                    {
                        Title = "Zero-Trust Identity Principles",
                        Summary = "Verify explicitly, enforce least privilege, and assume breach.",
                        OrderIndex = 1,
                        EstimatedMinutes = 40,
                        IsPublished = true,
                        ContentMarkdown = "# Zero-Trust Identity Principles\n\nZero-Trust replaces implicit network trust with continuous cryptographic verification.\n\n1. **Verify Explicitly:** Authenticate and authorize every request using identity, device posture, and session state.\n2. **Least Privilege:** Scope roles and claims narrowly with just-in-time elevation.\n3. **Assume Breach:** Segment blast radius and emit immutable UTC audit trails."
                    },
                    new Lesson
                    {
                        Title = "Secret Management & Key Rotation",
                        Summary = "Eliminate hardcoded credentials using secret managers and automated rotation.",
                        OrderIndex = 2,
                        EstimatedMinutes = 45,
                        IsPublished = true,
                        ContentMarkdown = "# Secret Management & Key Rotation\n\n- Keep `.env` and `appsettings.Local.json` strictly out of version control.\n- Use `dotnet user-secrets` locally and cloud secret managers in production.\n- Rotate JWT signing keys and database credentials on a scheduled cadence without downtime."
                    },
                    new Lesson
                    {
                        Title = "Continuous Auditing & Incident Readiness",
                        Summary = "Instrument UTC audit trails, rate limits, and anomaly alerts.",
                        OrderIndex = 3,
                        EstimatedMinutes = 50,
                        IsPublished = true,
                        ContentMarkdown = "# Continuous Auditing & Incident Readiness\n\n- Store all timestamps in UTC (`datetime2(3)`) for cross-region correlation.\n- Log authentication failures, token reuse detections, and role escalations.\n- Apply per-IP and per-identity rate limiting on sensitive auth endpoints."
                    }
                ]
            }
        };

        dbContext.Courses.AddRange(starterCourses);
        await dbContext.SaveChangesAsync(cancellationToken);
        LogSeededStarterCourses(logger, starterCourses.Count);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {CourseCount} starter cybersecurity courses.")]
    private static partial void LogSeededStarterCourses(ILogger logger, int courseCount);
}
