using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Domain.Constants;
using CyberLabAI.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace CyberLabAI.API.Tests;

public sealed class JwtTokenServiceTests
{
    private sealed class FixedDateTimeProvider(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow => utcNow;
    }

    [Fact]
    public void GenerateAccessTokenCreatesSignedJwtWithExpectedClaimsAndShortLifetime()
    {
        var fixedNow = new DateTime(2026, 12, 29, 18, 0, 0, DateTimeKind.Utc);
        var options = Options.Create(new JwtOptions
        {
            Issuer = "CyberLabAI.TestIssuer",
            Audience = "CyberLabAI.TestAudience",
            SigningKey = "TestSigningKey_AtLeast32BytesLong_1234567890!",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 14
        });

        var service = new JwtTokenService(options, new FixedDateTimeProvider(fixedNow));
        var userId = Guid.NewGuid();

        var result = service.GenerateAccessToken(userId, "architect@cyberlab.ai", [SystemRoles.Admin]);

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal(fixedNow.AddMinutes(15), result.ExpiresAtUtc);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Equal("CyberLabAI.TestIssuer", jwt.Issuer);
        Assert.Contains("CyberLabAI.TestAudience", jwt.Audiences);
        Assert.Equal(userId.ToString(), jwt.Subject);
        Assert.Equal("architect@cyberlab.ai", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == SystemRoles.Admin);
    }

    [Fact]
    public void GenerateRefreshTokenProducesHighEntropyTokenAndDeterministicSha256Hash()
    {
        var options = Options.Create(new JwtOptions
        {
            SigningKey = "TestSigningKey_AtLeast32BytesLong_1234567890!",
            RefreshTokenExpirationDays = 14
        });

        var service = new JwtTokenService(options, new FixedDateTimeProvider(DateTime.UtcNow));

        var first = service.GenerateRefreshToken();
        var second = service.GenerateRefreshToken();

        Assert.NotEqual(first.RawToken, second.RawToken);
        Assert.NotEqual(first.RawToken, first.TokenHash);
        Assert.Equal(64, first.TokenHash.Length);
        Assert.Equal(first.TokenHash, service.ComputeTokenHash(first.RawToken));
    }

    [Fact]
    public void GenerateAccessTokenThrowsWhenSigningKeyIsTooShort()
    {
        var options = Options.Create(new JwtOptions
        {
            SigningKey = "short-key"
        });

        var service = new JwtTokenService(options, new FixedDateTimeProvider(DateTime.UtcNow));

        Assert.Throws<InvalidOperationException>(() =>
            service.GenerateAccessToken(Guid.NewGuid(), "user@cyberlab.ai", [SystemRoles.PublicUser]));
    }
}
