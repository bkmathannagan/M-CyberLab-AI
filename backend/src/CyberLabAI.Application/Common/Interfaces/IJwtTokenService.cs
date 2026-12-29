namespace CyberLabAI.Application.Common.Interfaces;

public sealed record AccessTokenResult(string Token, DateTime ExpiresAtUtc);

public sealed record GeneratedRefreshToken(string RawToken, string TokenHash, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    AccessTokenResult GenerateAccessToken(
        Guid userId,
        string email,
        IReadOnlyCollection<string> roles);

    GeneratedRefreshToken GenerateRefreshToken();

    string ComputeTokenHash(string rawToken);
}
