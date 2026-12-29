using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CyberLabAI.Infrastructure.Persistence.Converters;

/// <summary>
/// Ensures all DateTime values are normalized to UTC before persistence and materialized as DateTimeKind.Utc.
/// </summary>
public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            toDb => toDb.Kind == DateTimeKind.Utc ? toDb : toDb.ToUniversalTime(),
            fromDb => DateTime.SpecifyKind(fromDb, DateTimeKind.Utc))
    {
    }
}

/// <summary>
/// Ensures all nullable DateTime values are normalized to UTC before persistence and materialized as DateTimeKind.Utc.
/// </summary>
public sealed class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
{
    public NullableUtcDateTimeConverter()
        : base(
            toDb => toDb.HasValue
                ? (toDb.Value.Kind == DateTimeKind.Utc ? toDb.Value : toDb.Value.ToUniversalTime())
                : null,
            fromDb => fromDb.HasValue
                ? DateTime.SpecifyKind(fromDb.Value, DateTimeKind.Utc)
                : null)
    {
    }
}
