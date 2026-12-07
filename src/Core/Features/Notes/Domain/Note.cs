using FSNotes.Core.Common.Abstractions;

namespace FSNotes.Core.Features.Notes.Domain;

/// <summary>
/// A markdown note. FolderId null = top level. Titles are unique per folder (checked by the note service,
/// unique index in the database as safety net).
/// </summary>
public sealed class Note : AggregateRoot
{
    public string Title { get; private set; } = string.Empty;

    public string Content { get; private set; } = string.Empty;

    public Guid? FolderId { get; private set; }

    private Note(Guid id, string title, Guid? folderId, string content) : base(id)
    {
        Title = title;
        FolderId = folderId;
        Content = content;
    }

    private Note() { }

    public static Note Create(string? title, Guid? folderId, string? content)
        => new(Guid.CreateVersion7(), NameRules.Validate(title, "title"), folderId, content ?? "");

    public void Rename(string? title) => Title = NameRules.Validate(title, "title");

    public void UpdateContent(string? content) => Content = content ?? "";

    public void MoveTo(Guid? folderId) => FolderId = folderId;
}
