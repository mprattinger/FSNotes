namespace FSNotes.Core.Common.Interfaces;

public interface IDateTimeProvider
{
    DateTime UtcDateTimeNow { get; }

    DateOnly UtcDateOnly { get; }

    TimeOnly UtcTimeOnly { get; }
}