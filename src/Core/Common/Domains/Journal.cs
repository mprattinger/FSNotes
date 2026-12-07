using FSNotes.Core.Common.Abstractions;

namespace FSNotes.Core.Common.Domains;

public class JournalEntity : AggregateRoot
{
    public string Text { get; set; } = string.Empty;

    public JournalEntity(string text, Guid? id = null) : base(id ?? Guid.CreateVersion7())
    {
        Text = text;
    }

    public void ModifyText(string text)
    {
        Text = text;
    }

    protected JournalEntity() { }
}
