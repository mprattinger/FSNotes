using FSNotes.Core.Common.Abstractions;

namespace FSNotes.Core.Features.Notes.Domain;

/// <summary>
/// A markdown note. FolderId null = top level. The title is not edited separately, it is the first line
/// of the content (see <see cref="NoteTitle"/>). Titles are unique per folder (checked by the note service,
/// unique index in the database as safety net).
/// </summary>
public sealed class Note : AggregateRoot
{
    public string Title { get; private set; } = string.Empty;

    public string Content { get; private set; } = string.Empty;

    public Guid? FolderId { get; private set; }

    private Note(Guid id, Guid? folderId, string content) : base(id)
    {
        FolderId = folderId;
        UpdateContent(content);
    }

    private Note() { }

    /// <exception cref="Common.Errors.DomainException">The content has no title line.</exception>
    public static Note Create(Guid? folderId, string? content)
        => new(Guid.CreateVersion7(), folderId, content ?? "");

    /// <summary>
    /// Replaces the content; the title follows the content's first line.
    /// </summary>
    /// <exception cref="Common.Errors.DomainException">The content has no title line.</exception>
    public void UpdateContent(string? content)
    {
        content ??= "";
        Title = NoteTitle.Require(content);
        Content = content;
    }

    public void MoveTo(Guid? folderId) => FolderId = folderId;
}
