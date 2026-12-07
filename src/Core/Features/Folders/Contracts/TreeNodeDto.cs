namespace FSNotes.Core.Features.Folders.Contracts;

/// <summary>
/// One entry of the notes tree: a folder (with children) or a note.
/// </summary>
public sealed record TreeNodeDto(Guid Id, string Name, bool IsNote, Guid? ParentId, IReadOnlyList<TreeNodeDto> Children);
