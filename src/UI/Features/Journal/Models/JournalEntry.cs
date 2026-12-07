using System.Text.Json.Serialization;

namespace FSNotes.UI.Features.Journal.Models;

public class JournalEntry
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string User { get; set; } = string.Empty;

    /// <summary>
    /// Journal entries have no title, they are identified by their creation date and time.
    /// </summary>
    [JsonIgnore]
    public string DisplayName => CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
}
