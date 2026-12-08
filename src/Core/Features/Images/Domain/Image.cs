using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Common.Errors;

namespace FSNotes.Core.Features.Images.Domain;

/// <summary>
/// Metadata of a stored image. The bytes live in an image store under <see cref="StorageKey"/>,
/// so the store can change (database today, object storage later) without touching notes.
/// </summary>
public sealed class Image : AggregateRoot
{
    public string ContentType { get; private set; } = string.Empty;
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;

    /// <summary>
    /// The note that references the image. Null while the note is still a draft (or after the note was deleted).
    /// </summary>
    public Guid? NoteId { get; private set; }

    private Image(Guid id) : base(id) { }

    private Image() { }

    public static Image Create(Guid id, string contentType, int width, int height, int sizeBytes, int maxBytes, string storageKey)
    {
        if (sizeBytes <= 0)
            throw new DomainException("The image is empty.");

        if (sizeBytes > maxBytes)
            throw new DomainException($"The image is too large ({sizeBytes / 1024 / 1024.0:0.0} MB after shrinking, max {maxBytes / 1024 / 1024.0:0.#} MB).");

        if (string.IsNullOrWhiteSpace(storageKey))
            throw new DomainException("The image has no storage key.");

        return new Image(id)
        {
            ContentType = contentType,
            Width = width,
            Height = height,
            SizeBytes = sizeBytes,
            StorageKey = storageKey,
        };
    }

    public void AttachTo(Guid noteId) => NoteId = noteId;
}
