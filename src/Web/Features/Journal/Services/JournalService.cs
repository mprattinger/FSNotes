using System.Text.Json;
using FSNotes.UI.Features.Journal.Models;
using FSNotes.UI.Features.Journal.Services;

namespace FSNotes.Web.Features.Journal.Services;

/// <summary>
/// Stores all journal entries as one JSON array in notes_root/journal/journal.json.
/// Registered as a singleton: every change is a read-modify-write of the whole file, guarded by a lock.
/// </summary>
public class JournalService : IJournalService
{
    const string DocRoot = "notes_root";
    const string JournalRoot = "journal";
    const string JournalFile = "journal.json";

    //Until there is a user management, every entry belongs to the local user
    const string CurrentUser = "local";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
    };

    private readonly string _filePath;
    private readonly ILogger<JournalService> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public JournalService(IWebHostEnvironment env, ILogger<JournalService> logger)
    {
        _logger = logger;

        var folder = Path.Combine(env.WebRootPath, DocRoot, JournalRoot);
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, JournalFile);
    }

    public async Task<IReadOnlyList<JournalEntry>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var entries = await ReadAllAsync(cancellationToken);
            return entries.OrderByDescending(e => e.CreatedAt).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<JournalEntry?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var entries = await ReadAllAsync(cancellationToken);
            return entries.FirstOrDefault(e => e.Id == id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<JournalEntry> SaveAsync(JournalEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var entries = await ReadAllAsync(cancellationToken);
            var now = DateTimeOffset.Now;

            var existing = entry.Id == Guid.Empty ? null : entries.FirstOrDefault(e => e.Id == entry.Id);
            JournalEntry stored;

            if (existing is null)
            {
                stored = new JournalEntry
                {
                    Id = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id,
                    Title = entry.Title,
                    Text = entry.Text,
                    CreatedAt = now,
                    UpdatedAt = now,
                    User = CurrentUser,
                };
                entries.Add(stored);
            }
            else
            {
                existing.Title = entry.Title;
                existing.Text = entry.Text;
                existing.UpdatedAt = now;
                stored = existing;
            }

            await WriteAllAsync(entries, cancellationToken);
            return Copy(stored);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var entries = await ReadAllAsync(cancellationToken);
            if (entries.RemoveAll(e => e.Id == id) > 0)
            {
                await WriteAllAsync(entries, cancellationToken);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<List<JournalEntry>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            if (stream.Length == 0)
            {
                return [];
            }

            return await JsonSerializer.DeserializeAsync<List<JournalEntry>>(stream, JsonOptions, cancellationToken) ?? [];
        }
        catch (JsonException ex)
        {
            //Never overwrite a file we cannot read: keep a copy and stop, so no entries get lost silently.
            var backup = Path.Combine(Path.GetDirectoryName(_filePath)!, $"journal.corrupt-{DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.Copy(_filePath, backup, overwrite: false);
            _logger.LogError(ex, "Journal file {File} could not be read. A copy was saved to {Backup}.", _filePath, backup);
            throw new InvalidOperationException($"The journal file could not be read. A copy was saved to '{backup}'.", ex);
        }
    }

    private async Task WriteAllAsync(List<JournalEntry> entries, CancellationToken cancellationToken)
    {
        //Write to a temp file first, then replace, so a crash never leaves a half-written journal.
        var tempPath = _filePath + ".tmp";
        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, entries, JsonOptions, cancellationToken);
        }

        File.Move(tempPath, _filePath, overwrite: true);
    }

    private static JournalEntry Copy(JournalEntry e) => new()
    {
        Id = e.Id,
        Title = e.Title,
        Text = e.Text,
        CreatedAt = e.CreatedAt,
        UpdatedAt = e.UpdatedAt,
        User = e.User,
    };
}
