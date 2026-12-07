using FSNotes.Core.Common.Errors;
using FSNotes.Core.Common.Formatting;
using FSNotes.Core.Common.Interfaces;
using FSNotes.Core.Features.Journal;
using FSNotes.Core.Features.Journal.Contracts;
using FSNotes.Core.Features.Journal.Domain;
using FSNotes.Core.Features.Notes.Contracts;
using FSNotes.Web.Features.Notes.Services;
using FSNotes.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FSNotes.Web.Features.Journal.Services;

public sealed class JournalService(IDbContextFactory<AppDbContext> dbFactory, IDateTimeProvider clock) : IJournalService
{
    public async Task<IReadOnlyList<JournalEntryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var entries = await db.JournalEntries.AsNoTracking()
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

        return entries.Select(ToDto).ToList();
    }

    public async Task<JournalEntryDto> CreateAsync(string text, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var entry = JournalEntry.Create(text);
        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);

        return ToDto(entry);
    }

    public async Task<JournalEntryDto> UpdateAsync(Guid id, string text, uint version, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var entry = await db.JournalEntries.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Journal entry", id);

        //Optimistic concurrency: only update if nobody changed the entry since it was loaded
        db.Entry(entry).Property(e => e.Version).OriginalValue = version;

        entry.UpdateText(text);
        await db.SaveChangesAsync(cancellationToken);

        return ToDto(entry);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.JournalEntries.Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<PromoteResult> PromoteToNoteAsync(Guid id, Guid? folderId, NoteConflict conflict, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var entry = await db.JournalEntries.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Journal entry", id);

        //Journal entries have no title: the note is named after the entry's date and time.
        //No file names anymore, so ':' is fine in the title.
        var title = clock.FormatLocal(entry.CreatedAt ?? clock.UtcDateTimeNow);
        var content = $"# {title}{Environment.NewLine}{Environment.NewLine}{entry.Text}";

        var note = await NoteWriter.CreateOrOverwriteAsync(db, title, folderId, content, conflict, cancellationToken);
        db.JournalEntries.Remove(entry);

        //Note and journal change in one SaveChanges = one transaction
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new NameConflictException(note.Title);
        }

        return new PromoteResult(note.Id, note.Title);
    }

    private static JournalEntryDto ToDto(JournalEntry e) => new(e.Id, e.Text, e.CreatedAt ?? default, e.UpdatedAt, e.Version);
}
