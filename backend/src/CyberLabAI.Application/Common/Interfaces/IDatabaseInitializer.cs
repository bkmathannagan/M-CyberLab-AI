namespace CyberLabAI.Application.Common.Interfaces;

/// <summary>
/// Applies pending database migrations and seeds required baseline data (e.g., system roles).
/// </summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task SeedAsync(CancellationToken cancellationToken = default);
}
