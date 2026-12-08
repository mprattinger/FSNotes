namespace FSNotes.Core.Features.Notes.Contracts;

/// <param name="Version">Concurrency token, must be passed back on update.</param>
public sealed record NoteDto(Guid Id, string Title, string Content, Guid? FolderId, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, uint Version);
