using FSNotes.Core.Common.Errors;
using FSNotes.Core.Features.Images;
using FSNotes.Core.Features.Notes.Contracts;
using FSNotes.Core.Features.Notes.Domain;
using FSNotes.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace FSNotes.Web.Features.Notes.Services;

/// <summary>
/// Note rules that need the database (title unique per folder, linking images). Works on the caller's
/// DbContext so several changes (e.g. promote: create note + delete journal entry) end up in one SaveChanges.
/// </summary>
public static partial class NoteWriter
{
    /// <summary>
    /// Creates a note, or with <see cref="NoteConflict.Overwrite"/> replaces the content of the existing one.
    /// Changes are tracked on <paramref name="db"/>, the caller saves.
    /// </summary>
    public static async Task<Note> CreateOrOverwriteAsync(AppDbContext db, string title, Guid? folderId, string content, NoteConflict conflict, CancellationToken ct)
    {
        //Validates the title (throws DomainException for empty/invalid titles)
        var note = Note.Create(title, folderId, content);

        await EnsureFolderExistsAsync(db, folderId, ct);

        var existing = await FindByTitleAsync(db, note.Title, folderId, excludeId: null, ct);
        if (existing is not null)
        {
            switch (conflict)
            {
                case NoteConflict.Overwrite:
                    existing.UpdateContent(content);
                    await LinkImagesAsync(db, existing.Id, content, ct);
                    return existing;

                case NoteConflict.KeepBoth:
                    note = Note.Create(await GetFreeTitleAsync(db, note.Title, folderId, ct), folderId, content);
                    break;

                default:
                    throw new NameConflictException(note.Title);
            }
        }

        db.Notes.Add(note);
        await LinkImagesAsync(db, note.Id, content, ct);
        return note;
    }

    public static Task<Note?> FindByTitleAsync(AppDbContext db, string title, Guid? folderId, Guid? excludeId, CancellationToken ct)
    {
        var lower = title.Trim().ToLower();
        return db.Notes.FirstOrDefaultAsync(n => n.FolderId == folderId && n.Title.ToLower() == lower && n.Id != excludeId, ct);
    }

    public static async Task EnsureFolderExistsAsync(AppDbContext db, Guid? folderId, CancellationToken ct)
    {
        if (folderId is { } id && !await db.Folders.AnyAsync(f => f.Id == id, ct))
            throw new NotFoundException("Folder", id);
    }

    private static async Task<string> GetFreeTitleAsync(AppDbContext db, string title, Guid? folderId, CancellationToken ct)
    {
        for (var counter = 2; ; counter++)
        {
            var candidate = $"{title} ({counter})";
            if (await FindByTitleAsync(db, candidate, folderId, excludeId: null, ct) is null)
                return candidate;
        }
    }

    /// <summary>
    /// Attaches every image referenced as /images/{id} in the content to the note
    /// (only images of the current user that are not attached to another note).
    /// </summary>
    public static async Task LinkImagesAsync(AppDbContext db, Guid noteId, string content, CancellationToken ct)
    {
        var ids = ImageIdRegex().Matches(content)
            .Select(m => Guid.TryParse(m.Groups["id"].Value, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
            return;

        var images = await db.Images
            .Where(i => ids.Contains(i.Id) && (i.NoteId == null || i.NoteId == noteId))
            .ToListAsync(ct);

        foreach (var image in images)
            image.AttachTo(noteId);
    }

    [GeneratedRegex(@"/images/(?<id>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})")]
    private static partial Regex ImageIdRegex();

    public static NoteDto ToDto(this Note n) => new(n.Id, n.Title, n.Content, n.FolderId, n.CreatedAt ?? default, n.UpdatedAt, n.Version);

    internal static string UrlFor(Guid imageId) => IImageService.UrlFor(imageId);
}
