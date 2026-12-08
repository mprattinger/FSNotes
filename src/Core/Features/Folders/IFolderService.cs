using FSNotes.Core.Features.Folders.Contracts;

namespace FSNotes.Core.Features.Folders;

public interface IFolderService
{
    /// <summary>
    /// Folders and notes as a tree (top level first, folders before notes, each sorted by name).
    /// </summary>
    Task<IReadOnlyList<TreeNodeDto>> GetTreeAsync(CancellationToken cancellationToken = default);

    /// <exception cref="Common.Errors.NameConflictException">A folder with that name exists in the parent.</exception>
    Task<Guid> CreateAsync(string name, Guid? parentId, CancellationToken cancellationToken = default);

    Task RenameAsync(Guid id, string name, CancellationToken cancellationToken = default);

    /// <exception cref="Common.Errors.DomainException">Target is the folder itself or one of its subfolders.</exception>
    Task MoveAsync(Guid id, Guid? parentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Number of subfolders and notes (recursive), to ask the user before deleting.
    /// </summary>
    Task<(int Folders, int Notes)> CountContentAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the folder. With <paramref name="recursive"/> = false only an empty folder can be deleted.
    /// </summary>
    Task DeleteAsync(Guid id, bool recursive, CancellationToken cancellationToken = default);
}
