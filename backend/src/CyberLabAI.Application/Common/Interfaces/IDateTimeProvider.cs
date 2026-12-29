namespace CyberLabAI.Application.Common.Interfaces;

/// <summary>
/// Provides the current UTC timestamp for auditing and domain logic.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
