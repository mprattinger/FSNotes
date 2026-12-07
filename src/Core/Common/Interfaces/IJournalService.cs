using FSNotes.Core.Common.Domains;

namespace FSNotes.Core.Common.Interfaces;

public interface IJournalService
{
    /// <summary>
    /// All journal entries, newest first.
    /// </summary>
    Task<IReadOnlyList<JournalEntity>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<JournalEntity?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the entry if <see cref="JournalEntry.Id"/> is empty, otherwise updates the text of the existing entry.
    /// </summary>
    /// <returns>The stored entry</returns>
    Task<JournalEntity> SaveAsync(JournalEntity entry, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}