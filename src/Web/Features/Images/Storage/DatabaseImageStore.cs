using FSNotes.Core.Features.Images;
using FSNotes.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FSNotes.Web.Features.Images.Storage;

/// <summary>
/// v1 image store: bytes in the image_contents table. To move images to a storage service later,
/// add another <see cref="IImageStore"/>, switch the registration and copy image_contents over (keys stay the same).
/// </summary>
public sealed class DatabaseImageStore(IDbContextFactory<AppDbContext> dbFactory) : IImageStore
{
    public async Task PutAsync(string storageKey, byte[] data, string contentType, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.ImageContents.Add(new ImageContent { StorageKey = storageKey, Data = data });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var data = await db.ImageContents.AsNoTracking()
            .Where(c => c.StorageKey == storageKey)
            .Select(c => c.Data)
            .FirstOrDefaultAsync(cancellationToken);

        return data is null ? null : new MemoryStream(data, writable: false);
    }

    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.ImageContents.Where(c => c.StorageKey == storageKey).ExecuteDeleteAsync(cancellationToken);
    }
}
