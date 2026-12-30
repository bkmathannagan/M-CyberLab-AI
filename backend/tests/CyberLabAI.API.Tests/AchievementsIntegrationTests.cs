using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberLabAI.Application.Features.Achievements.DTOs;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Application.Features.Labs.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CyberLabAI.API.Tests;

[Collection("SharedSeededUsers")]
public sealed class AchievementsIntegrationTests
{
    private const string SeedPassword = "CyberLab!SeedTest2026";

    [Fact]
    public async Task CompletingPracticeLabAutoIssuesVerifiableCertificateBadgeAndNotification()
    {
        await using var factory = new CyberLabApiFactory(
            strictPermitLimit: 100,
            enableDefaultUserSeeding: true,
            defaultSeedPassword: SeedPassword);

        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });

        var instructorToken = await LoginAsync(client, "instructor@cyberlab.ai", SeedPassword);

        // Register fresh learner
        var learnerEmail = $"cert.{Guid.NewGuid():N}@cyberlab.ai";
        var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = learnerEmail,
            Password = SeedPassword,
            ConfirmPassword = SeedPassword,
            FirstName = "Ananya",
            LastName = "Devi"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var learnerAuth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(learnerAuth);
        var learnerToken = learnerAuth.AccessToken;

        // Instructor creates a 1-task lab for fast completion
        using var createLabReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/labs");
        createLabReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", instructorToken);
        createLabReq.Content = JsonContent.Create(new CreatePracticeLabRequest
        {
            Title = $"Cert Lab {Guid.NewGuid():N}"[..24],
            Summary = "Verify certificate issuance.",
            ScenarioMarkdown = "# Cert Lab",
            Category = "Defense",
            Difficulty = "Beginner",
            EstimatedMinutes = 10,
            IsPublished = true,
            Tasks =
            [
                new CreateLabTaskRequest
                {
                    OrderIndex = 1,
                    Title = "Complete checklist",
                    Instructions = "Verify control.",
                    RequiresFlag = false,
                    Points = 100
                }
            ]
        });
        var createLabResp = await client.SendAsync(createLabReq);
        Assert.Equal(HttpStatusCode.Created, createLabResp.StatusCode);
        var lab = await createLabResp.Content.ReadFromJsonAsync<PracticeLabDetailDto>();
        Assert.NotNull(lab);

        // Learner starts and completes the lab
        using var startReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{lab.Id}/start");
        startReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", learnerToken);
        Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(startReq)).StatusCode);

        var taskId = lab.Tasks.First().Id;
        using var doneReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{lab.Id}/tasks/{taskId}/complete");
        doneReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", learnerToken);
        doneReq.Content = JsonContent.Create(new CompleteLabTaskRequest());
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(doneReq)).StatusCode);

        // Fetch achievements -> auto-issues certificate + notification + Hands-On Defender badge
        using var achReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/achievements");
        achReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", learnerToken);
        var achResp = await client.SendAsync(achReq);
        Assert.Equal(HttpStatusCode.OK, achResp.StatusCode);
        var summary = await achResp.Content.ReadFromJsonAsync<AchievementsSummaryDto>();
        Assert.NotNull(summary);
        Assert.True(summary.TotalPoints >= 100);
        Assert.Contains(summary.Badges, b => b.Code == "LAB_DEFENDER" && b.Earned);
        Assert.Single(summary.Certificates);
        Assert.Equal(1, summary.UnreadNotificationsCount);

        var certCode = summary.Certificates.First().VerificationCode;
        Assert.StartsWith("CLAB-", certCode, StringComparison.Ordinal);

        // Public anonymous certificate verification works!
        var verifyResp = await client.GetAsync($"/api/v1/certificates/verify/{certCode}");
        Assert.Equal(HttpStatusCode.OK, verifyResp.StatusCode);
        var verified = await verifyResp.Content.ReadFromJsonAsync<CertificateVerificationDto>();
        Assert.NotNull(verified);
        Assert.True(verified.IsValid);
        Assert.Equal(certCode, verified.VerificationCode);

        // Mark all notifications read
        using var readAllReq = new HttpRequestMessage(HttpMethod.Put, "/api/v1/notifications/read-all");
        readAllReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", learnerToken);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(readAllReq)).StatusCode);

        using var notifReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/notifications");
        notifReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", learnerToken);
        var notifications = await (await client.SendAsync(notifReq)).Content.ReadFromJsonAsync<NotificationDto[]>();
        Assert.NotNull(notifications);
        Assert.All(notifications, n => Assert.True(n.IsRead));
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth.AccessToken;
    }
}
