using FSNotes.Core.Features.Notes.Contracts;

namespace FSNotes.Core.Features.Notes;

public interface INoteService
{
    Task<NoteDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a note. Images referenced as /images/{id} in the content are linked to it.
    /// </summary>
    /// <exception cref="Common.Errors.NameConflictException">Title exists in the folder and <paramref name="conflict"/> is Fail.</exception>
    Task<NoteDto> CreateAsync(string title, Guid? folderId, string content, NoteConflict conflict = NoteConflict.Fail, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates title and content. Images referenced as /images/{id} in the content are linked to the note.
    /// </summary>
    /// <exception cref="Common.Errors.ConcurrencyException">The note was changed since <paramref name="version"/>.</exception>
    /// <exception cref="Common.Errors.NameConflictException">Another note in the folder has that title.</exception>
    Task<NoteDto> UpdateAsync(Guid id, string title, string content, uint version, CancellationToken cancellationToken = default);

    Task MoveAsync(Guid id, Guid? folderId, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Full-text search over title and content (prefix matching), plus a fuzzy match on the title.
    /// </summary>
    Task<IReadOnlyList<NoteSearchResultDto>> SearchAsync(string term, int maxResults = 20, CancellationToken cancellationToken = default);
}
