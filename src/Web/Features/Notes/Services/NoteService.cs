using FSNotes.Core.Common.Errors;
using FSNotes.Core.Features.Notes;
using FSNotes.Core.Features.Notes.Contracts;
using FSNotes.Web.Infrastructure.Persistence;
using FSNotes.Web.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using System.Text.RegularExpressions;

namespace FSNotes.Web.Features.Notes.Services;

public sealed partial class NoteService(IDbContextFactory<AppDbContext> dbFactory) : INoteService
{
    public async Task<NoteDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var note = await db.Notes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
        return note?.ToDto();
    }

    public async Task<NoteDto> CreateAsync(string title, Guid? folderId, string content, NoteConflict conflict = NoteConflict.Fail, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var note = await NoteWriter.CreateOrOverwriteAsync(db, title, folderId, content, conflict, cancellationToken);
        await SaveAsync(db, note.Title, cancellationToken);

        return note.ToDto();
    }

    public async Task<NoteDto> UpdateAsync(Guid id, string title, string content, uint version, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var note = await db.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw new NotFoundException("Note", id);

        //Optimistic concurrency: the update only succeeds if nobody changed the note since it was loaded
        db.Entry(note).Property(n => n.Version).OriginalValue = version;

        note.Rename(title);
        note.UpdateContent(content);

        if (await NoteWriter.FindByTitleAsync(db, note.Title, note.FolderId, excludeId: note.Id, cancellationToken) is not null)
            throw new NameConflictException(note.Title);

        await NoteWriter.LinkImagesAsync(db, note.Id, content, cancellationToken);
        await SaveAsync(db, note.Title, cancellationToken);

        return note.ToDto();
    }

    public async Task MoveAsync(Guid id, Guid? folderId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var note = await db.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw new NotFoundException("Note", id);

        if (note.FolderId == folderId)
            return;

        await NoteWriter.EnsureFolderExistsAsync(db, folderId, cancellationToken);

        if (await NoteWriter.FindByTitleAsync(db, note.Title, folderId, excludeId: note.Id, cancellationToken) is not null)
            throw new NameConflictException(note.Title);

        note.MoveTo(folderId);
        await SaveAsync(db, note.Title, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        //Images of the note keep existing with note_id = null (ON DELETE SET NULL)
        await db.Notes.Where(n => n.Id == id).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NoteSearchResultDto>> SearchAsync(string term, int maxResults = 20, CancellationToken cancellationToken = default)
    {
        term = (term ?? "").Trim();
        if (term.Length == 0)
            return [];

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        //Prefix query: "foo bar" -> "foo:* & bar:*" (only letters/digits, so user input cannot break the tsquery syntax)
        var words = WordRegex().Matches(term).Select(m => m.Value.ToLowerInvariant()).Distinct().ToList();
        var tsQuery = words.Count > 0 ? string.Join(" & ", words.Select(w => w + ":*")) : null;
        var like = "%" + EscapeLike(term) + "%";

        var query = db.Notes.AsNoTracking();

        //Title matches first, then by full-text rank
        IQueryable<Core.Features.Notes.Domain.Note> ordered = tsQuery is null
            ? query.Where(n => EF.Functions.ILike(n.Title, like, "\\"))
                   .OrderBy(n => n.Title)
            : query.Where(n => EF.Property<NpgsqlTsVector>(n, NoteConfiguration.SearchVector).Matches(EF.Functions.ToTsQuery("simple", tsQuery))
                               || EF.Functions.ILike(n.Title, like, "\\"))
                   .OrderByDescending(n => EF.Functions.ILike(n.Title, like, "\\"))
                   .ThenByDescending(n => EF.Property<NpgsqlTsVector>(n, NoteConfiguration.SearchVector).Rank(EF.Functions.ToTsQuery("simple", tsQuery)))
                   .ThenBy(n => n.Title);

        var results = await ordered
            .Take(maxResults)
            .Select(n => new { n.Id, n.Title, n.FolderId })
            .ToListAsync(cancellationToken);

        if (results.Count == 0)
            return [];

        var folders = await db.Folders.AsNoTracking()
            .Select(f => new { f.Id, f.Name, f.ParentId })
            .ToDictionaryAsync(f => f.Id, cancellationToken);

        string PathOf(Guid? folderId)
        {
            var names = new List<string>();
            var guard = 0;
            while (folderId is { } id && folders.TryGetValue(id, out var folder) && guard++ < 100)
            {
                names.Insert(0, folder.Name);
                folderId = folder.ParentId;
            }
            return string.Join(" / ", names);
        }

        return results.Select(r => new NoteSearchResultDto(r.Id, r.Title, PathOf(r.FolderId))).ToList();
    }

    private static async Task SaveAsync(AppDbContext db, string title, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            //Someone created a note with the same title in the meantime
            throw new NameConflictException(title);
        }
    }

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordRegex();
}
