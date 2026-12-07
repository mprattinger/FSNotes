using FSNotes.Core.Features.Images;
using FSNotes.Core.Features.Images.Contracts;
using FSNotes.Core.Features.Images.Domain;
using FSNotes.Web.Features.Images.Processing;
using FSNotes.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FSNotes.Web.Features.Images.Services;

public sealed class ImageService(
    IDbContextFactory<AppDbContext> dbFactory,
    IImageStore store,
    ImageProcessor processor,
    IOptions<ImageOptions> options,
    ILogger<ImageService> logger) : IImageService
{
    public async Task<ImageRefDto> UploadAsync(byte[] data, string? contentType, CancellationToken cancellationToken = default)
    {
        var processed = processor.Process(data);

        var id = Guid.CreateVersion7();
        var storageKey = id.ToString("N");

        //Validates the size limit before anything is stored
        var image = Image.Create(id, processed.ContentType, processed.Width, processed.Height, processed.Data.Length, options.Value.MaxBytes, storageKey);

        //Bytes first, then metadata. If the metadata fails the bytes are removed again.
        await store.PutAsync(storageKey, processed.Data, processed.ContentType, cancellationToken);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            db.Images.Add(image);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            try
            {
                await store.DeleteAsync(storageKey, CancellationToken.None);
            }
            catch (Exception cleanupError)
            {
                logger.LogWarning(cleanupError, "Could not remove image data {StorageKey} after a failed upload.", storageKey);
            }
            throw;
        }

        return new ImageRefDto(id, IImageService.UrlFor(id));
    }

    public async Task<ImageContentDto?> OpenReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        //The query filter makes sure only the current user's images are found
        var image = await db.Images.AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new { i.StorageKey, i.ContentType })
            .FirstOrDefaultAsync(cancellationToken);

        if (image is null)
            return null;

        var stream = await store.OpenReadAsync(image.StorageKey, cancellationToken);
        return stream is null ? null : new ImageContentDto(stream, image.ContentType);
    }
}
