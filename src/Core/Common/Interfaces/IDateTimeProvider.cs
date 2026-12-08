namespace FSNotes.Core.Common.Interfaces;

/// <summary>
/// The only source of date and time in the app. Values are stored as UTC,
/// "local" always means the server's time zone.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcDateTimeNow { get; }

    DateOnly UtcDateOnly { get; }

    TimeOnly UtcTimeOnly { get; }

    /// <summary>
    /// Current date and time in the server's time zone.
    /// </summary>
    DateTime LocalNow { get; }

    /// <summary>
    /// Converts a UTC value (e.g. CreatedAt from the database) into the server's time zone.
    /// </summary>
    DateTime ToLocal(DateTime utc);
}
