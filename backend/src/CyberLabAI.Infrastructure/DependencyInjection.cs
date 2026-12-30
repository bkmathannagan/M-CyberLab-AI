using System.Security.Claims;
using System.Text;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Security;
using CyberLabAI.Domain.Constants;
using CyberLabAI.Infrastructure.Identity;
using CyberLabAI.Infrastructure.Persistence;
using CyberLabAI.Infrastructure.Persistence.Interceptors;
using CyberLabAI.Infrastructure.Security;
using CyberLabAI.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CyberLabAI.Infrastructure;

/// <summary>
/// Registers Infrastructure layer services (EF Core 10, SQL Server, ASP.NET Core Identity,
/// JWT Bearer authentication, role-based authorization, auditing, and seeding).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<AuditableEntitySaveChangesInterceptor>();
        services.AddScoped<IEmailNotificationService, LoggingEmailNotificationService>();

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<CyberLabDbContext>((serviceProvider, options) =>
        {
            var auditInterceptor = serviceProvider.GetRequiredService<AuditableEntitySaveChangesInterceptor>();
            options.AddInterceptors(auditInterceptor);

            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(CyberLabDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            });
        });

        services.AddScoped<ICyberLabDbContext>(provider =>
            provider.GetRequiredService<CyberLabDbContext>());

        services.AddDataProtection();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 4;

                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<CyberLabDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = false;

                var keyBytes = string.IsNullOrWhiteSpace(jwtOptions.SigningKey)
                    ? new byte[32]
                    : Encoding.UTF8.GetBytes(jwtOptions.SigningKey);

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = ClaimTypes.NameIdentifier,
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (!Guid.TryParse(userIdValue, out var userId))
                        {
                            context.Fail("Invalid subject claim.");
                            return;
                        }

                        var userManager = context.HttpContext.RequestServices
                            .GetRequiredService<UserManager<ApplicationUser>>();
                        var user = await userManager.FindByIdAsync(userId.ToString());

                        if (user is null || !user.IsActive || await userManager.IsLockedOutAsync(user))
                        {
                            context.Fail("Account is inactive or unavailable.");
                        }
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.RequireSuperAdmin, policy =>
                policy.RequireRole(SystemRoles.SuperAdmin))
            .AddPolicy(AuthorizationPolicies.RequireAdmin, policy =>
                policy.RequireRole(SystemRoles.SuperAdmin, SystemRoles.Admin))
            .AddPolicy(AuthorizationPolicies.RequireInstructor, policy =>
                policy.RequireRole(SystemRoles.SuperAdmin, SystemRoles.Admin, SystemRoles.Instructor))
            .AddPolicy(AuthorizationPolicies.RequireAuthenticatedUser, policy =>
                policy.RequireAuthenticatedUser());

        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
        services.Configure<Services.EmailOptions>(configuration.GetSection(Services.EmailOptions.SectionName));
        services.Configure<Tutor.AiTutorOptions>(configuration.GetSection(Tutor.AiTutorOptions.SectionName));
        services.AddHttpClient("AiTutor", client => client.Timeout = TimeSpan.FromSeconds(20));
        services.AddScoped<IEmailNotificationService, Services.SmtpEmailNotificationService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ICourseService, Courses.CourseService>();
        services.AddScoped<IQuizService, Quizzes.QuizService>();
        services.AddScoped<IPracticeLabService, Labs.PracticeLabService>();
        services.AddScoped<ICyberRangeService, Labs.CyberRangeService>();
        services.AddScoped<IAiTutorService, Tutor.AiTutorService>();
        services.AddScoped<IAdminManagementService, Admin.AdminManagementService>();
        services.AddScoped<IAchievementsService, Achievements.AchievementsService>();
        services.AddScoped<IOrganizationService, Organizations.OrganizationService>();
        services.AddScoped<IDatabaseInitializer, CyberLabDbContextInitializer>();

        return services;
    }
}
