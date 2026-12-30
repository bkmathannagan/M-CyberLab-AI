namespace CyberLabAI.Infrastructure.Persistence;

/// <summary>
/// Configuration for optional development/testing default user seeding.
/// Never commit real passwords; supply Seed__DefaultUserPassword via environment or user-secrets.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool EnableDefaultUsers { get; set; }
    public string DefaultUserPassword { get; set; } = string.Empty;
}
