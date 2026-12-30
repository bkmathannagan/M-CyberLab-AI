using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Application.Features.Labs.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CyberLabAI.API.Tests;

[Collection("SharedSeededUsers")]
public sealed class CyberRangeIntegrationTests
{
    private const string SeedPassword = "CyberLab!SeedTest2026";

    [Fact]
    public async Task CyberRangeLaunchesExecutesCommandsCapturesFlagIsolatesUsersAndStops()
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

        var user1 = await RegisterAsync(client, $"range1.{Guid.NewGuid():N}@cyberlab.ai");
        var user2 = await RegisterAsync(client, $"range2.{Guid.NewGuid():N}@cyberlab.ai");

        // 1. Find starter network firewall lab
        using var labsReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/labs");
        labsReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user1.AccessToken);
        var labs = await (await client.SendAsync(labsReq)).Content.ReadFromJsonAsync<PracticeLabListItemDto[]>();
        Assert.NotNull(labs);
        var netLab = labs.First(l => l.Category.Contains("Network", StringComparison.OrdinalIgnoreCase));

        // 2. User 1 starts Cyber Range sandbox -> 201 Created
        using var startReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{netLab.Id}/sandbox/start");
        startReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user1.AccessToken);
        var startResp = await client.SendAsync(startReq);
        Assert.Equal(HttpStatusCode.Created, startResp.StatusCode);
        var sandbox = await startResp.Content.ReadFromJsonAsync<LabSandboxInstanceDto>();
        Assert.NotNull(sandbox);
        Assert.Equal("Running", sandbox.Status);
        Assert.StartsWith("10.10.", sandbox.TargetIp, StringComparison.Ordinal);

        // 3. User 2 cannot execute in User 1's sandbox (no sandbox running for User 2 -> 400)
        using var user2ExecReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{netLab.Id}/sandbox/exec");
        user2ExecReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user2.AccessToken);
        user2ExecReq.Content = JsonContent.Create(new ExecuteSandboxCommandRequest { Command = "whoami" });
        var user2ExecResp = await client.SendAsync(user2ExecReq);
        Assert.Equal(HttpStatusCode.BadRequest, user2ExecResp.StatusCode);

        // 4. User 1 runs inspection commands and captures the flag via verify-acl
        using var catReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{netLab.Id}/sandbox/exec");
        catReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user1.AccessToken);
        catReq.Content = JsonContent.Create(new ExecuteSandboxCommandRequest { Command = "cat /etc/firewall/rules.conf" });
        var catRes = await (await client.SendAsync(catReq)).Content.ReadFromJsonAsync<ExecuteSandboxCommandResponse>();
        Assert.NotNull(catRes);
        Assert.Equal(0, catRes.ExitCode);
        Assert.Contains("DEFAULT_INPUT=ACCEPT", catRes.OutputText, StringComparison.Ordinal);

        using var verifyReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{netLab.Id}/sandbox/exec");
        verifyReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user1.AccessToken);
        verifyReq.Content = JsonContent.Create(new ExecuteSandboxCommandRequest { Command = "verify-acl" });
        var verifyRes = await (await client.SendAsync(verifyReq)).Content.ReadFromJsonAsync<ExecuteSandboxCommandResponse>();
        Assert.NotNull(verifyRes);
        Assert.Contains("CYBERLAB{deny-by-default}", verifyRes.OutputText, StringComparison.Ordinal);
        Assert.Equal(2, verifyRes.TotalCommandCount);

        // 5. User 1 stops sandbox -> 200 OK (Status = Stopped)
        using var stopReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{netLab.Id}/sandbox/stop");
        stopReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user1.AccessToken);
        var stopResp = await client.SendAsync(stopReq);
        Assert.Equal(HttpStatusCode.OK, stopResp.StatusCode);
        var stopped = await stopResp.Content.ReadFromJsonAsync<LabSandboxInstanceDto>();
        Assert.NotNull(stopped);
        Assert.Equal("Stopped", stopped.Status);

        // 6. GET active sandbox after stop returns 204 NoContent
        using var getAfterStopReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/labs/{netLab.Id}/sandbox");
        getAfterStopReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user1.AccessToken);
        var getAfterStopResp = await client.SendAsync(getAfterStopReq);
        Assert.Equal(HttpStatusCode.NoContent, getAfterStopResp.StatusCode);
    }

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = email,
            Password = SeedPassword,
            ConfirmPassword = SeedPassword,
            FirstName = "Range",
            LastName = "Analyst"
        });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth;
    }
}
