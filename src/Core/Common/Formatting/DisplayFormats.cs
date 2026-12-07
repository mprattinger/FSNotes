using FSNotes.Core.Common.Interfaces;

namespace FSNotes.Core.Common.Formatting;

public static class DisplayFormats
{
    /// <summary>
    /// Date and time as shown in the UI and used as journal entry name, e.g. "2026-12-07 10:03".
    /// </summary>
    public const string DateTime = "yyyy-MM-dd HH:mm";

    /// <summary>
    /// Formats a UTC value in the server's time zone.
    /// </summary>
    public static string FormatLocal(this IDateTimeProvider clock, System.DateTime utc)
        => clock.ToLocal(utc).ToString(DateTime);
}
