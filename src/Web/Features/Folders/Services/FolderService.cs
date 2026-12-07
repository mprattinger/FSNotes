using FSNotes.Core.Common.Errors;
using FSNotes.Core.Features.Folders;
using FSNotes.Core.Features.Folders.Contracts;
using FSNotes.Core.Features.Folders.Domain;
using FSNotes.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FSNotes.Web.Features.Folders.Services;

public sealed class FolderService(IDbContextFactory<AppDbContext> dbFactory) : IFolderService
{
    public async Task<IReadOnlyList<TreeNodeDto>> GetTreeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        //A user's tree is small: load folder names and note titles once and build the tree in memory
        var folders = await db.Folders.AsNoTracking()
            .Select(f => new { f.Id, f.Name, f.ParentId })
            .ToListAsync(cancellationToken);
        var notes = await db.Notes.AsNoTracking()
            .Select(n => new { n.Id, n.Title, n.FolderId })
            .ToListAsync(cancellationToken);

        var foldersByParent = folders.ToLookup(f => f.ParentId);
        var notesByFolder = notes.ToLookup(n => n.FolderId);

        IReadOnlyList<TreeNodeDto> Build(Guid? parentId, int depth)
        {
            //Depth guard against corrupt data (cycles)
            if (depth > 64)
                return [];

            var subFolders = foldersByParent[parentId]
                .OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(f => new TreeNodeDto(f.Id, f.Name, false, f.ParentId, Build(f.Id, depth + 1)));

            var folderNotes = notesByFolder[parentId]
                .OrderBy(n => n.Title, StringComparer.CurrentCultureIgnoreCase)
                .Select(n => new TreeNodeDto(n.Id, n.Title, true, n.FolderId, []));

            return subFolders.Concat(folderNotes).ToList();
        }

        return Build(null, 0);
    }

    public async Task<Guid> CreateAsync(string name, Guid? parentId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var folder = Folder.Create(name, parentId);
        await EnsureFolderExistsAsync(db, parentId, cancellationToken);
        await EnsureNameIsFreeAsync(db, folder.Name, parentId, excludeId: null, cancellationToken);

        db.Folders.Add(folder);
        await SaveAsync(db, folder.Name, cancellationToken);

        return folder.Id;
    }

    public async Task RenameAsync(Guid id, string name, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var folder = await FindAsync(db, id, cancellationToken);
        folder.Rename(name);
        await EnsureNameIsFreeAsync(db, folder.Name, folder.ParentId, excludeId: id, cancellationToken);

        await SaveAsync(db, folder.Name, cancellationToken);
    }

    public async Task MoveAsync(Guid id, Guid? parentId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var folder = await FindAsync(db, id, cancellationToken);
        if (folder.ParentId == parentId)
            return;

        await EnsureFolderExistsAsync(db, parentId, cancellationToken);

        if (parentId is { } target)
        {
            var subtree = await GetSubtreeIdsAsync(db, id, cancellationToken);
            if (subtree.Contains(target))
                throw new DomainException("A folder cannot be moved into one of its own subfolders.");
        }

        folder.MoveTo(parentId);
        await EnsureNameIsFreeAsync(db, folder.Name, parentId, excludeId: id, cancellationToken);

        await SaveAsync(db, folder.Name, cancellationToken);
    }

    public async Task<(int Folders, int Notes)> CountContentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var subtree = await GetSubtreeIdsAsync(db, id, cancellationToken);
        var notes = await db.Notes.CountAsync(n => n.FolderId != null && subtree.Contains(n.FolderId.Value), cancellationToken);

        return (subtree.Count - 1, notes);
    }

    public async Task DeleteAsync(Guid id, bool recursive, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var subtree = await GetSubtreeIdsAsync(db, id, cancellationToken);
        if (subtree.Count == 0)
            return;

        var hasNotes = await db.Notes.AnyAsync(n => n.FolderId != null && subtree.Contains(n.FolderId.Value), cancellationToken);
        if (!recursive && (subtree.Count > 1 || hasNotes))
            throw new DomainException("The folder is not empty.");

        //Notes first, then the whole folder subtree in one statement (FKs are NO ACTION = checked at statement end)
        //(Aspire enables retries, so the transaction has to run inside the execution strategy)
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Notes.Where(n => n.FolderId != null && subtree.Contains(n.FolderId.Value)).ExecuteDeleteAsync(cancellationToken);
            await db.Folders.Where(f => subtree.Contains(f.Id)).ExecuteDeleteAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    /// <summary>
    /// The folder itself and all its subfolders (empty if the folder does not exist).
    /// </summary>
    private static async Task<HashSet<Guid>> GetSubtreeIdsAsync(AppDbContext db, Guid id, CancellationToken ct)
    {
        var folders = await db.Folders.AsNoTracking()
            .Select(f => new { f.Id, f.ParentId })
            .ToListAsync(ct);

        if (!folders.Any(f => f.Id == id))
            return [];

        var children = folders.ToLookup(f => f.ParentId);
        var result = new HashSet<Guid>();
        var pending = new Stack<Guid>([id]);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!result.Add(current))
                continue;

            foreach (var child in children[current])
                pending.Push(child.Id);
        }

        return result;
    }

    private static async Task<Folder> FindAsync(AppDbContext db, Guid id, CancellationToken ct)
        => await db.Folders.FirstOrDefaultAsync(f => f.Id == id, ct) ?? throw new NotFoundException("Folder", id);

    private static async Task EnsureFolderExistsAsync(AppDbContext db, Guid? folderId, CancellationToken ct)
    {
        if (folderId is { } id && !await db.Folders.AnyAsync(f => f.Id == id, ct))
            throw new NotFoundException("Folder", id);
    }

    private static async Task EnsureNameIsFreeAsync(AppDbContext db, string name, Guid? parentId, Guid? excludeId, CancellationToken ct)
    {
        var lower = name.ToLower();
        if (await db.Folders.AnyAsync(f => f.ParentId == parentId && f.Name.ToLower() == lower && f.Id != excludeId, ct))
            throw new NameConflictException(name);
    }

    private static async Task SaveAsync(AppDbContext db, string name, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new NameConflictException(name);
        }
    }
}
