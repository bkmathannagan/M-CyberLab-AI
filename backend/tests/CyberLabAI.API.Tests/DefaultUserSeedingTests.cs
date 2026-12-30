using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Domain.Constants;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CyberLabAI.API.Tests;

[Collection("SharedSeededUsers")]
public sealed class DefaultUserSeedingTests
{
    private const string SeedPassword = "CyberLab!SeedTest2026";

    [Fact]
    public async Task InitializerSeedsOneDefaultUserPerRoleWithExpectedAuthorization()
    {
        await using var factory = new CyberLabApiFactory(
            strictPermitLimit: 100,
            enableDefaultUserSeeding: true,
            defaultSeedPassword: SeedPassword);

        await factory.InitializeDatabaseAsync();
        // Run a second time to verify idempotency
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });

        var expectedAccounts = new (string Email, string Role, bool CanAccessAdmin)[]
        {
            ("superadmin@cyberlab.ai", SystemRoles.SuperAdmin, true),
            ("admin@cyberlab.ai", SystemRoles.Admin, true),
            ("instructor@cyberlab.ai", SystemRoles.Instructor, false),
            ("student@cyberlab.ai", SystemRoles.Student, false),
            ("professional@cyberlab.ai", SystemRoles.Professional, false),
            ("public@cyberlab.ai", SystemRoles.PublicUser, false)
        };

        foreach (var (email, expectedRole, canAccessAdmin) in expectedAccounts)
        {
            var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
            {
                Email = email,
                Password = SeedPassword
            });
            Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);

            var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>();
            Assert.NotNull(auth);
            Assert.Contains(expectedRole, auth.User.Roles);
            Assert.True(auth.User.EmailConfirmed);

            using var adminReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/status");
            adminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
            var adminResp = await client.SendAsync(adminReq);

            Assert.Equal(
                canAccessAdmin ? HttpStatusCode.OK : HttpStatusCode.Forbidden,
                adminResp.StatusCode);
        }
    }
}
