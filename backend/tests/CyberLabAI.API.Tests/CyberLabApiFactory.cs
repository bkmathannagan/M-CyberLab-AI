using CyberLabAI.Application.Common.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CyberLabAI.API.Tests;

public sealed class CyberLabApiFactory(
    int strictPermitLimit = 100,
    bool enableDefaultUserSeeding = false,
    string? defaultSeedPassword = null) : WebApplicationFactory<Program>
{
    private const string TestSigningKey = "CyberLabAI_IntegrationTest_SigningKey_2026_Min32Bytes!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var connectionString = Environment.GetEnvironmentVariable("CYBERLAB_TEST_CONNECTION_STRING")
            ?? throw new InvalidOperationException(
                "CYBERLAB_TEST_CONNECTION_STRING environment variable must be set to run live SQL Server integration tests.");

        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("Jwt:Issuer", "CyberLabAI.API");
        builder.UseSetting("Jwt:Audience", "CyberLabAI.Clients");
        builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("Jwt:AccessTokenExpirationMinutes", "15");
        builder.UseSetting("Jwt:RefreshTokenExpirationDays", "14");
        builder.UseSetting("RateLimiting:Auth:StrictPermitLimit", strictPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.UseSetting("RateLimiting:Auth:StrictWindowSeconds", "60");
        builder.UseSetting("RateLimiting:Auth:RefreshPermitLimit", "100");
        builder.UseSetting("RateLimiting:Auth:RefreshWindowSeconds", "60");
        builder.UseSetting("Seed:EnableDefaultUsers", enableDefaultUserSeeding.ToString());
        builder.UseSetting("Seed:DefaultUserPassword", defaultSeedPassword ?? string.Empty);
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
        await initializer.InitializeAsync();
        await initializer.SeedAsync();
    }
}
