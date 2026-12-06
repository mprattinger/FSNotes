namespace FSNotes.UI.Features.Journal.Models;

public class JournalEntry
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string User { get; set; } = string.Empty;
}
