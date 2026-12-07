namespace FSNotes.Core.Features.Images;

/// <summary>
/// Where image bytes live. The only abstraction that changes when images move from the database
/// to a storage service (MinIO/S3, Azure Blob): add an implementation and switch the registration.
/// </summary>
public interface IImageStore
{
    /// <summary>
    /// Stores the data under the given key (keys are chosen by the caller and never reused).
    /// Writes immediately (not part of the caller's unit of work): the caller deletes the key again if its own save fails.
    /// </summary>
    Task PutAsync(string storageKey, byte[] data, string contentType, CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
