using FSNotes.Core.Common.Abstractions;

namespace FSNotes.Core.Features.Folders.Domain;

/// <summary>
/// A folder in the notes tree. ParentId null = top level.
/// Name uniqueness within the parent and "no move into own subtree" need data and are checked by the folder service
/// (the database has a unique index as safety net).
/// </summary>
public sealed class Folder : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;

    public Guid? ParentId { get; private set; }

    private Folder(Guid id, string name, Guid? parentId) : base(id)
    {
        Name = name;
        ParentId = parentId;
    }

    private Folder() { }

    public static Folder Create(string? name, Guid? parentId) => new(Guid.CreateVersion7(), NameRules.Validate(name, "folder name"), parentId);

    public void Rename(string? name) => Name = NameRules.Validate(name, "folder name");

    public void MoveTo(Guid? parentId)
    {
        if (parentId == Id)
            throw new Common.Errors.DomainException("A folder cannot be moved into itself.");

        ParentId = parentId;
    }
}
