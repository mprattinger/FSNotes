using FSNotes.UI.Features.Journal.Models;

namespace FSNotes.UI.Features.Journal.Services;

public interface IJournalService
{
    /// <summary>
    /// All journal entries, newest first.
    /// </summary>
    Task<IReadOnlyList<JournalEntry>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<JournalEntry?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the entry if <see cref="JournalEntry.Id"/> is empty, otherwise updates title and text of the existing entry.
    /// </summary>
    /// <returns>The stored entry</returns>
    Task<JournalEntry> SaveAsync(JournalEntry entry, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
