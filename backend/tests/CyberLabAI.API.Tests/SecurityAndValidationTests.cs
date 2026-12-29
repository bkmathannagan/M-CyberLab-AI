using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Application.Features.Dashboard.DTOs;
using CyberLabAI.Application.Features.Users.DTOs;
using CyberLabAI.Domain.Constants;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;

namespace CyberLabAI.API.Tests;

public sealed class SecurityAndValidationTests : IAsyncLifetime
{
    private CyberLabApiFactory _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _factory = new CyberLabApiFactory();
        await _factory.InitializeDatabaseAsync();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task InvalidAndExpiredJwtAreRejectedWith401()
    {
        // 1. Malformed / invalid signature JWT
        using var invalidReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard");
        invalidReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.valid.jwt.token");
        var invalidResp = await _client.SendAsync(invalidReq);
        Assert.Equal(HttpStatusCode.Unauthorized, invalidResp.StatusCode);

        // 2. Validly signed but expired JWT (expired 10 minutes ago, beyond 30s clock skew)
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes("CyberLabAI_IntegrationTest_SigningKey_2026_Min32Bytes!"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expiredToken = new JwtSecurityToken(
            issuer: "CyberLabAI.API",
            audience: "CyberLabAI.Clients",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, SystemRoles.PublicUser)
            ],
            notBefore: DateTime.UtcNow.AddMinutes(-25),
            expires: DateTime.UtcNow.AddMinutes(-10),
            signingCredentials: credentials);

        var expiredJwtString = new JwtSecurityTokenHandler().WriteToken(expiredToken);

        using var expiredReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users/profile");
        expiredReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", expiredJwtString);
        var expiredResp = await _client.SendAsync(expiredReq);
        Assert.Equal(HttpStatusCode.Unauthorized, expiredResp.StatusCode);
    }

    [Fact]
    public async Task InvalidInputReturns400ValidationErrorWithoutExposingInternals()
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "not-an-email",
            Password = "weak",
            ConfirmPassword = "different",
            FirstName = "",
            LastName = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SqlException", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CorsAllowsConfiguredOriginAndBlocksUntrustedOrigin()
    {
        // Allowed origin
        using var allowedReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/login");
        allowedReq.Headers.Add("Origin", "http://localhost:5173");
        allowedReq.Headers.Add("Access-Control-Request-Method", "POST");
        var allowedResp = await _client.SendAsync(allowedReq);
        Assert.True(allowedResp.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedOrigins));
        Assert.Contains("http://localhost:5173", allowedOrigins);
        Assert.True(allowedResp.Headers.TryGetValues("Access-Control-Allow-Credentials", out var allowCreds));
        Assert.Contains("true", allowCreds);

        // Disallowed origin
        using var blockedReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/login");
        blockedReq.Headers.Add("Origin", "https://malicious.example");
        blockedReq.Headers.Add("Access-Control-Request-Method", "POST");
        var blockedResp = await _client.SendAsync(blockedReq);
        Assert.False(blockedResp.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task ApiResponsesNeverExposeSensitiveSecurityFieldsAndDashboardReturnsLiveSummary()
    {
        var email = $"sec.{Guid.NewGuid():N}@cyberlab.ai";
        const string password = "CyberLab!StrongPassword2026";

        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = email,
            Password = password,
            ConfirmPassword = password,
            FirstName = "Sec",
            LastName = "Tester",
            DisplayName = "Sec Tester"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        var regRaw = await regResp.Content.ReadAsStringAsync();
        AssertNoSensitiveFields(regRaw);

        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Null(auth.RefreshToken);

        // Verify Dashboard endpoint requires auth and returns live data without sensitive fields
        var unauthDash = await _client.GetAsync("/api/v1/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthDash.StatusCode);

        using var dashReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard");
        dashReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var dashResp = await _client.SendAsync(dashReq);
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);

        var dashRaw = await dashResp.Content.ReadAsStringAsync();
        AssertNoSensitiveFields(dashRaw);

        var dash = await dashResp.Content.ReadFromJsonAsync<DashboardSummaryResponse>();
        Assert.NotNull(dash);
        Assert.Equal("Sec Tester", dash.DisplayName);
        Assert.NotEmpty(dash.RecentActivities);

        // Verify Profile response does not expose sensitive fields
        using var profReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users/profile");
        profReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var profResp = await _client.SendAsync(profReq);
        Assert.Equal(HttpStatusCode.OK, profResp.StatusCode);
        AssertNoSensitiveFields(await profResp.Content.ReadAsStringAsync());

        // Verify Profile validation rejects invalid 3-letter country code
        using var badProfReq = new HttpRequestMessage(HttpMethod.Put, "/api/v1/users/profile");
        badProfReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        badProfReq.Content = JsonContent.Create(new UpdateUserProfileRequest
        {
            FirstName = "Sec",
            LastName = "Tester",
            CountryCode = "IND"
        });
        var badProfResp = await _client.SendAsync(badProfReq);
        Assert.Equal(HttpStatusCode.BadRequest, badProfResp.StatusCode);
    }

    private static void AssertNoSensitiveFields(string json)
    {
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("securityStamp", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("concurrencyStamp", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tokenHash", json, StringComparison.OrdinalIgnoreCase);
    }
}
