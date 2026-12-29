namespace CyberLabAI.Application.Common.Interfaces;

/// <summary>
/// Resolves the current authenticated user identifier for entity auditing.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }
}
