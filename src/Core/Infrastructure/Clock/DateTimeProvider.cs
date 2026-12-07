using FSNotes.Core.Common.Interfaces;

namespace FSNotes.Core.Infrastructure.Clock;

public class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcDateTimeNow => DateTime.UtcNow;

    public DateOnly UtcDateOnly => DateOnly.FromDateTime(UtcDateTimeNow);

    public TimeOnly UtcTimeOnly => TimeOnly.FromDateTime(UtcDateTimeNow);

    public DateTime LocalNow => ToLocal(UtcDateTimeNow);

    public DateTime ToLocal(DateTime utc)
    {
        //Values from the database come back as UTC, but be safe with unspecified kinds
        var value = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(value, TimeZoneInfo.Local);
    }
}
