using CyberLabAI.Domain.Constants;
using CyberLabAI.Domain.Entities;

namespace CyberLabAI.Domain.Tests;

public sealed class DatabaseFoundationDomainTests
{
    [Fact]
    public void SystemRolesContainsAllSixDefaultRoles()
    {
        var roleNames = SystemRoles.All.Select(r => r.Name).ToArray();

        Assert.Equal(6, roleNames.Length);
        Assert.Contains(SystemRoles.SuperAdmin, roleNames);
        Assert.Contains(SystemRoles.Admin, roleNames);
        Assert.Contains(SystemRoles.Instructor, roleNames);
        Assert.Contains(SystemRoles.Student, roleNames);
        Assert.Contains(SystemRoles.Professional, roleNames);
        Assert.Contains(SystemRoles.PublicUser, roleNames);
    }

    [Fact]
    public void RefreshTokenIsActiveReflectsExpirationAndRevocation()
    {
        var now = new DateTime(2026, 12, 29, 18, 0, 0, DateTimeKind.Utc);
        var token = new RefreshToken
        {
            UserId = Guid.NewGuid(),
            TokenHash = "sha256-hashed-token-value",
            ExpiresAtUtc = now.AddDays(7)
        };

        Assert.True(token.IsActive(now));
        Assert.False(token.IsExpired(now));
        Assert.False(token.IsRevoked);

        token.RevokedAtUtc = now.AddMinutes(5);
        Assert.True(token.IsRevoked);
        Assert.False(token.IsActive(now.AddMinutes(5)));
    }
}
