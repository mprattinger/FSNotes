namespace FSNotes.Core.Features.Notes.Contracts;

/// <param name="FolderPath">Folder names from the top, e.g. "Work / KI". Empty for top-level notes.</param>
public sealed record NoteSearchResultDto(Guid Id, string Title, string FolderPath);
