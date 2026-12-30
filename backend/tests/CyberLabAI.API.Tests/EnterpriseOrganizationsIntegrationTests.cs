using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Application.Features.Organizations.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CyberLabAI.API.Tests;

[Collection("SharedSeededUsers")]
public sealed class EnterpriseOrganizationsIntegrationTests
{
    private const string SeedPassword = "CyberLab!SeedTest2026";

    [Fact]
    public async Task OrganizationsManageTenantsSeatsPlansAndEnforceAccessControl()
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

        var owner = await RegisterAsync(client, $"orgowner.{Guid.NewGuid():N}@cyberlab.ai");
        var member = await RegisterAsync(client, $"orgmember.{Guid.NewGuid():N}@cyberlab.ai");
        var outsider = await RegisterAsync(client, $"outsider.{Guid.NewGuid():N}@cyberlab.ai");

        // 1. Owner creates organization on Free plan (5 seats)
        using var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/organizations");
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);
        createReq.Content = JsonContent.Create(new CreateOrganizationRequest
        {
            Name = $"SOC Academy {Guid.NewGuid():N}"[..24],
            Domain = "socacademy.edu"
        });
        var createResp = await client.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var org = await createResp.Content.ReadFromJsonAsync<OrganizationDetailDto>();
        Assert.NotNull(org);
        Assert.Equal("Free", org.PlanTier);
        Assert.Equal(5, org.MaxSeats);
        Assert.Equal(1, org.ActiveMembersCount);

        // 2. Outsider cannot view organization -> 403 Forbidden
        using var outsiderReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/organizations/{org.Id}");
        outsiderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", outsider.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(outsiderReq)).StatusCode);

        // 3. Owner adds member by email -> 200 OK (2 active members)
        using var addReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/organizations/{org.Id}/members");
        addReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);
        addReq.Content = JsonContent.Create(new AddOrganizationMemberRequest
        {
            Email = member.User.Email,
            OrgRole = "Member"
        });
        var addResp = await client.SendAsync(addReq);
        Assert.Equal(HttpStatusCode.OK, addResp.StatusCode);
        var afterAdd = await addResp.Content.ReadFromJsonAsync<OrganizationDetailDto>();
        Assert.NotNull(afterAdd);
        Assert.Equal(2, afterAdd.ActiveMembersCount);

        // 4. Member cannot change subscription plan -> 403 Forbidden
        using var memberPlanReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/organizations/{org.Id}/plan");
        memberPlanReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", member.AccessToken);
        memberPlanReq.Content = JsonContent.Create(new UpdateOrganizationPlanRequest { PlanTier = "Pro" });
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(memberPlanReq)).StatusCode);

        // 5. Owner upgrades plan to Pro -> 25 seats
        using var ownerPlanReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/organizations/{org.Id}/plan");
        ownerPlanReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);
        ownerPlanReq.Content = JsonContent.Create(new UpdateOrganizationPlanRequest { PlanTier = "Pro" });
        var ownerPlanResp = await client.SendAsync(ownerPlanReq);
        Assert.Equal(HttpStatusCode.OK, ownerPlanResp.StatusCode);
        var upgraded = await ownerPlanResp.Content.ReadFromJsonAsync<OrganizationDetailDto>();
        Assert.NotNull(upgraded);
        Assert.Equal("Pro", upgraded.PlanTier);
        Assert.Equal(25, upgraded.MaxSeats);

        // 6. Owner removes member -> back to 1 member
        using var removeReq = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/v1/organizations/{org.Id}/members/{member.User.Id}");
        removeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);
        var removeResp = await client.SendAsync(removeReq);
        Assert.Equal(HttpStatusCode.OK, removeResp.StatusCode);
        var afterRemove = await removeResp.Content.ReadFromJsonAsync<OrganizationDetailDto>();
        Assert.NotNull(afterRemove);
        Assert.Equal(1, afterRemove.ActiveMembersCount);
    }

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, string email)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = email,
            Password = SeedPassword,
            ConfirmPassword = SeedPassword,
            FirstName = "Enterprise",
            LastName = "User"
        });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth;
    }
}
