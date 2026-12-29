namespace CyberLabAI.Infrastructure.Security;

/// <summary>
/// JWT signing and lifetime configuration bound from the "Jwt" section (secrets supplied via env or user-secrets).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "CyberLabAI.API";
    public string Audience { get; set; } = "CyberLabAI.Clients";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int RefreshTokenExpirationDays { get; set; } = 14;
}
