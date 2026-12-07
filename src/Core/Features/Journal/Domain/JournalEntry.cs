using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Common.Errors;

namespace FSNotes.Core.Features.Journal.Domain;

/// <summary>
/// A plain-text journal entry. It has no title: it is identified by the date and time it was created.
/// </summary>
public sealed class JournalEntry : AggregateRoot
{
    public string Text { get; private set; } = string.Empty;

    private JournalEntry(Guid id, string text) : base(id)
    {
        Text = text;
    }

    private JournalEntry() { }

    public static JournalEntry Create(string? text) => new(Guid.CreateVersion7(), Validate(text));

    public void UpdateText(string? text) => Text = Validate(text);

    private static string Validate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("A journal entry needs some text.");

        return text;
    }
}
