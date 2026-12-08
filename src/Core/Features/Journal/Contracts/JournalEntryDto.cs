namespace FSNotes.Core.Features.Journal.Contracts;

/// <param name="CreatedAtUtc">Also the entry's name, shown via IDateTimeProvider in the server's time zone.</param>
/// <param name="Version">Concurrency token, must be passed back on update.</param>
public sealed record JournalEntryDto(Guid Id, string Text, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, uint Version);
