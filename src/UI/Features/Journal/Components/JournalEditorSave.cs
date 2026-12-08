namespace FSNotes.UI.Features.Journal.Components;

/// <param name="Id">Guid.Empty for a new entry.</param>
/// <param name="Version">Version the edited entry was loaded with (concurrency check).</param>
public sealed record JournalEditorSave(Guid Id, uint Version, string Text)
{
    public bool IsNew => Id == Guid.Empty;
}
