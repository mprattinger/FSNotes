namespace FSNotes.Core.Features.Notes.Contracts;

/// <summary>
/// What to do when a note with the same title already exists in the target folder.
/// </summary>
public enum NoteConflict
{
    /// <summary>Throw a NameConflictException so the UI can ask the user.</summary>
    Fail,

    /// <summary>Replace the content of the existing note.</summary>
    Overwrite,

    /// <summary>Create the note with a free title: "Title (2)", "Title (3)", …</summary>
    KeepBoth,
}
