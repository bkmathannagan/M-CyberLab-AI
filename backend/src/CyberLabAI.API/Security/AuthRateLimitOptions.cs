namespace CyberLabAI.API.Security;

public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";
    public const string StrictPolicyName = "auth-strict";
    public const string RefreshPolicyName = "auth-refresh";

    public int StrictPermitLimit { get; set; } = 10;
    public int StrictWindowSeconds { get; set; } = 60;
    public int RefreshPermitLimit { get; set; } = 30;
    public int RefreshWindowSeconds { get; set; } = 60;
}
