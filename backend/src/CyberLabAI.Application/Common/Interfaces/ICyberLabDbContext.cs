using CyberLabAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Application.Common.Interfaces;

/// <summary>
/// Application-layer abstraction over CyberLabDbContext.
/// </summary>
public interface ICyberLabDbContext
{
    DbSet<UserProfile> UserProfiles { get; }
    DbSet<UserPreference> UserPreferences { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
