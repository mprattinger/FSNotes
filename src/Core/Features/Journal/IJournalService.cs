using FSNotes.Core.Features.Journal.Contracts;
using FSNotes.Core.Features.Notes.Contracts;

namespace FSNotes.Core.Features.Journal;

public interface IJournalService
{
    /// <summary>
    /// All journal entries, newest first.
    /// </summary>
    Task<IReadOnlyList<JournalEntryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<JournalEntryDto> CreateAsync(string text, CancellationToken cancellationToken = default);

    /// <exception cref="Common.Errors.ConcurrencyException">The entry was changed since <paramref name="version"/>.</exception>
    Task<JournalEntryDto> UpdateAsync(Guid id, string text, uint version, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a note from the entry (title = the entry's date and time, content = "# title" + text)
    /// and deletes the entry, in one transaction.
    /// </summary>
    /// <param name="folderId">Target folder, null = root.</param>
    /// <param name="conflict">What to do if a note with that title already exists in the folder.</param>
    /// <exception cref="Common.Errors.NameConflictException">A note with that title exists and <paramref name="conflict"/> is <see cref="NoteConflict.Fail"/>.</exception>
    Task<PromoteResult> PromoteToNoteAsync(Guid id, Guid? folderId, NoteConflict conflict, CancellationToken cancellationToken = default);
}
