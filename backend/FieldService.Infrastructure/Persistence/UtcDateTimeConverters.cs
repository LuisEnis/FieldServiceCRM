using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FieldService.Infrastructure.Persistence;

// SQL Server stores dates without any time zone information, so EF reads them back as "unspecified".
// These converters mark everything as UTC on the way out, so the JSON ends with "Z".

public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            value => UtcDateTimeConversion.ToUtc(value),
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}

public class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
{
    public NullableUtcDateTimeConverter()
        : base(
            value => value.HasValue ? UtcDateTimeConversion.ToUtc(value.Value) : value,
            value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value)
    {
    }
}

internal static class UtcDateTimeConversion
{
    // What is written to the database is always UTC: local times are converted,
    // and "unspecified" values are treated as UTC (that is what the app always means).
    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Utc => value,
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}