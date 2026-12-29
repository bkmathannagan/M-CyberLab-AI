using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberLabAI.API.Security;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Application.Features.Users.DTOs;
using CyberLabAI.Domain.Constants;
using CyberLabAI.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CyberLabAI.API.Tests;

public sealed class AuthIntegrationTests : IAsyncLifetime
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
    public async Task RegistrationLoginProfileAndAdminAuthorizationWorkEndToEnd()
    {
        var email = $"user.{Guid.NewGuid():N}@cyberlab.ai";
        const string password = "CyberLab!StrongPassword2026";

        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = email,
            Password = password,
            ConfirmPassword = password,
            FirstName = "Ada",
            LastName = "Lovelace",
            DisplayName = "Ada L."
        });

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var registerPayload = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(registerPayload);
        Assert.False(string.IsNullOrWhiteSpace(registerPayload.AccessToken));
        Assert.Null(registerPayload.RefreshToken);
        Assert.Contains(SystemRoles.PublicUser, registerPayload.User.Roles);

        var cookies = ExtractCookies(registerResponse);
        Assert.True(cookies.ContainsKey(AuthCookieManager.RefreshTokenCookieName));
        Assert.True(cookies.ContainsKey(AuthCookieManager.CsrfCookieName));

        var setCookieHeaders = registerResponse.Headers.GetValues("Set-Cookie").ToArray();
        var refreshCookieHeader = setCookieHeaders.Single(h => h.StartsWith(AuthCookieManager.RefreshTokenCookieName + "=", StringComparison.Ordinal));
        Assert.Contains("httponly", refreshCookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", refreshCookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", refreshCookieHeader, StringComparison.OrdinalIgnoreCase);

        // Unauthenticated profile request must fail with 401
        var unauthProfile = await _client.GetAsync("/api/v1/users/profile");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthProfile.StatusCode);

        // Authenticated profile retrieval
        using var getProfileRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users/profile");
        getProfileRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", registerPayload.AccessToken);
        var profileResponse = await _client.SendAsync(getProfileRequest);
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);

        var profile = await profileResponse.Content.ReadFromJsonAsync<UserProfileResponse>();
        Assert.NotNull(profile);
        Assert.Equal("Ada", profile.FirstName);
        Assert.Equal("Lovelace", profile.LastName);

        // Authenticated profile update
        using var updateProfileRequest = new HttpRequestMessage(HttpMethod.Put, "/api/v1/users/profile");
        updateProfileRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", registerPayload.AccessToken);
        updateProfileRequest.Content = JsonContent.Create(new UpdateUserProfileRequest
        {
            FirstName = "Ada",
            LastName = "Byron",
            DisplayName = "Countess Ada",
            Bio = "Lead Security Researcher",
            Organization = "CyberLab AI",
            JobTitle = "Principal Architect",
            CountryCode = "IN"
        });
        var updateResponse = await _client.SendAsync(updateProfileRequest);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updatedProfile = await updateResponse.Content.ReadFromJsonAsync<UserProfileResponse>();
        Assert.NotNull(updatedProfile);
        Assert.Equal("Byron", updatedProfile.LastName);
        Assert.Equal("Countess Ada", updatedProfile.DisplayName);
        Assert.Equal("IN", updatedProfile.CountryCode);

        // PublicUser must be forbidden from Admin endpoint
        using var forbiddenAdminReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/status");
        forbiddenAdminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", registerPayload.AccessToken);
        var forbiddenAdminResp = await _client.SendAsync(forbiddenAdminReq);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenAdminResp.StatusCode);

        // Invalid password login must return 401
        var badLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = email,
            Password = "WrongPassword!1234"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        // Promote to Admin via real Identity UserManager and verify Admin endpoint access
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email);
            Assert.NotNull(user);
            var addRoleResult = await userManager.AddToRoleAsync(user, SystemRoles.Admin);
            Assert.True(addRoleResult.Succeeded);
        }

        var adminLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        var adminAuth = await adminLogin.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(adminAuth);
        Assert.Contains(SystemRoles.Admin, adminAuth.User.Roles);

        using var allowedAdminReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/status");
        allowedAdminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
        var allowedAdminResp = await _client.SendAsync(allowedAdminReq);
        Assert.Equal(HttpStatusCode.OK, allowedAdminResp.StatusCode);

        // Deactivate account and confirm immediate rejection of both JWT and login
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email);
            Assert.NotNull(user);
            user.IsActive = false;
            await userManager.UpdateAsync(user);
        }

        using var deactivatedProfileReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users/profile");
        deactivatedProfileReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
        var deactivatedProfileResp = await _client.SendAsync(deactivatedProfileReq);
        Assert.Equal(HttpStatusCode.Unauthorized, deactivatedProfileResp.StatusCode);

        var deactivatedLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        Assert.Equal(HttpStatusCode.Forbidden, deactivatedLogin.StatusCode);
    }

    [Fact]
    public async Task WebCookieRefreshEnforcesCsrfRotatesTokensDetectsReuseAndSupportsLogout()
    {
        var email = $"csrf.{Guid.NewGuid():N}@cyberlab.ai";
        const string password = "CyberLab!StrongPassword2026";

        var registerResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = email,
            Password = password,
            ConfirmPassword = password,
            FirstName = "Grace",
            LastName = "Hopper"
        });
        Assert.Equal(HttpStatusCode.Created, registerResp.StatusCode);

        var initialCookies = ExtractCookies(registerResp);
        var initialRefresh = initialCookies[AuthCookieManager.RefreshTokenCookieName];
        var initialCsrf = initialCookies[AuthCookieManager.CsrfCookieName];

        // 1. Missing CSRF header must be rejected with 403
        using var missingCsrfReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        missingCsrfReq.Headers.Add("Cookie", BuildCookieHeader(initialRefresh, initialCsrf));
        missingCsrfReq.Content = JsonContent.Create(new RefreshTokenRequest());
        var missingCsrfResp = await _client.SendAsync(missingCsrfReq);
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrfResp.StatusCode);

        // 2. Valid CSRF header rotates refresh token
        using var validRefreshReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        validRefreshReq.Headers.Add("Cookie", BuildCookieHeader(initialRefresh, initialCsrf));
        validRefreshReq.Headers.Add(AuthCookieManager.CsrfHeaderName, initialCsrf);
        validRefreshReq.Content = JsonContent.Create(new RefreshTokenRequest());
        var validRefreshResp = await _client.SendAsync(validRefreshReq);
        Assert.Equal(HttpStatusCode.OK, validRefreshResp.StatusCode);

        var rotatedCookies = ExtractCookies(validRefreshResp);
        var rotatedRefresh = rotatedCookies[AuthCookieManager.RefreshTokenCookieName];
        var rotatedCsrf = rotatedCookies[AuthCookieManager.CsrfCookieName];
        Assert.NotEqual(initialRefresh, rotatedRefresh);

        // 3. Replaying old refresh token triggers reuse detection and revokes the entire family
        using var replayReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        replayReq.Headers.Add("Cookie", BuildCookieHeader(initialRefresh, rotatedCsrf));
        replayReq.Headers.Add(AuthCookieManager.CsrfHeaderName, rotatedCsrf);
        replayReq.Content = JsonContent.Create(new RefreshTokenRequest());
        var replayResp = await _client.SendAsync(replayReq);
        Assert.Equal(HttpStatusCode.Unauthorized, replayResp.StatusCode);

        // 4. Even the rotated token from the compromised family is now revoked
        using var compromisedFamilyReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        compromisedFamilyReq.Headers.Add("Cookie", BuildCookieHeader(rotatedRefresh, rotatedCsrf));
        compromisedFamilyReq.Headers.Add(AuthCookieManager.CsrfHeaderName, rotatedCsrf);
        compromisedFamilyReq.Content = JsonContent.Create(new RefreshTokenRequest());
        var compromisedFamilyResp = await _client.SendAsync(compromisedFamilyReq);
        Assert.Equal(HttpStatusCode.Unauthorized, compromisedFamilyResp.StatusCode);

        // 5. Re-login and test logout revocation
        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loginCookies = ExtractCookies(loginResp);

        using var logoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logoutReq.Headers.Add("Cookie", BuildCookieHeader(
            loginCookies[AuthCookieManager.RefreshTokenCookieName],
            loginCookies[AuthCookieManager.CsrfCookieName]));
        logoutReq.Headers.Add(AuthCookieManager.CsrfHeaderName, loginCookies[AuthCookieManager.CsrfCookieName]);
        logoutReq.Content = JsonContent.Create(new LogoutRequest());
        var logoutResp = await _client.SendAsync(logoutReq);
        Assert.Equal(HttpStatusCode.OK, logoutResp.StatusCode);

        using var postLogoutRefreshReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        postLogoutRefreshReq.Headers.Add("Cookie", BuildCookieHeader(
            loginCookies[AuthCookieManager.RefreshTokenCookieName],
            loginCookies[AuthCookieManager.CsrfCookieName]));
        postLogoutRefreshReq.Headers.Add(AuthCookieManager.CsrfHeaderName, loginCookies[AuthCookieManager.CsrfCookieName]);
        postLogoutRefreshReq.Content = JsonContent.Create(new RefreshTokenRequest());
        var postLogoutRefreshResp = await _client.SendAsync(postLogoutRefreshReq);
        Assert.Equal(HttpStatusCode.Unauthorized, postLogoutRefreshResp.StatusCode);
    }

    [Fact]
    public async Task MobileClientUsesJsonRefreshTokensAndSupportsForgotPasswordFoundation()
    {
        var email = $"mobile.{Guid.NewGuid():N}@cyberlab.ai";
        const string password = "CyberLab!StrongPassword2026";

        using var registerReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/register");
        registerReq.Headers.Add(AuthCookieManager.ClientTypeHeaderName, "mobile");
        registerReq.Content = JsonContent.Create(new RegisterRequest
        {
            Email = email,
            Password = password,
            ConfirmPassword = password,
            FirstName = "Alan",
            LastName = "Turing"
        });
        var registerResp = await _client.SendAsync(registerReq);
        Assert.Equal(HttpStatusCode.Created, registerResp.StatusCode);

        var initialAuth = await registerResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(initialAuth);
        Assert.False(string.IsNullOrWhiteSpace(initialAuth.RefreshToken));

        using var refreshReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refreshReq.Headers.Add(AuthCookieManager.ClientTypeHeaderName, "mobile");
        refreshReq.Content = JsonContent.Create(new RefreshTokenRequest
        {
            RefreshToken = initialAuth.RefreshToken
        });
        var refreshResp = await _client.SendAsync(refreshReq);
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);

        var rotatedAuth = await refreshResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(rotatedAuth);
        Assert.False(string.IsNullOrWhiteSpace(rotatedAuth.RefreshToken));
        Assert.NotEqual(initialAuth.RefreshToken, rotatedAuth.RefreshToken);

        // Forgot-password & resend-verification foundations return uniform 200 OK
        var forgotResp = await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest
        {
            Email = email
        });
        Assert.Equal(HttpStatusCode.OK, forgotResp.StatusCode);

        var resendResp = await _client.PostAsJsonAsync("/api/v1/auth/resend-verification", new ResendVerificationRequest
        {
            Email = email
        });
        Assert.Equal(HttpStatusCode.OK, resendResp.StatusCode);
    }

    [Fact]
    public async Task AuthEndpointsEnforceRateLimiting()
    {
        await using var strictFactory = new CyberLabApiFactory(strictPermitLimit: 2);
        await strictFactory.InitializeDatabaseAsync();
        using var strictClient = strictFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var loginPayload = new LoginRequest
        {
            Email = "nonexistent@cyberlab.ai",
            Password = "InvalidPassword!1234"
        };

        var r1 = await strictClient.PostAsJsonAsync("/api/v1/auth/login", loginPayload);
        var r2 = await strictClient.PostAsJsonAsync("/api/v1/auth/login", loginPayload);
        var r3 = await strictClient.PostAsJsonAsync("/api/v1/auth/login", loginPayload);

        Assert.Equal(HttpStatusCode.Unauthorized, r1.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, r2.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, r3.StatusCode);
    }

    private static Dictionary<string, string> ExtractCookies(HttpResponseMessage response)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!response.Headers.TryGetValues("Set-Cookie", out var headers))
        {
            return result;
        }

        foreach (var header in headers)
        {
            var pair = header.Split(';', 2)[0];
            var eqIndex = pair.IndexOf('=', StringComparison.Ordinal);
            if (eqIndex > 0)
            {
                var name = pair[..eqIndex].Trim();
                var value = pair[(eqIndex + 1)..].Trim();
                result[name] = value;
            }
        }

        return result;
    }

    private static string BuildCookieHeader(string refreshToken, string csrfToken) =>
        $"{AuthCookieManager.RefreshTokenCookieName}={refreshToken}; {AuthCookieManager.CsrfCookieName}={csrfToken}";
}
