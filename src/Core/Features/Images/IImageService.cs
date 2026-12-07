using FSNotes.Core.Features.Images.Contracts;

namespace FSNotes.Core.Features.Images;

public interface IImageService
{
    /// <summary>
    /// Shrinks the image (max dimension, re-encode), stores it and returns its URL.
    /// </summary>
    /// <exception cref="Common.Errors.DomainException">Not an image, or still too large after shrinking.</exception>
    Task<ImageRefDto> UploadAsync(byte[] data, string? contentType, CancellationToken cancellationToken = default);

    Task<ImageContentDto?> OpenReadAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Relative URL used in markdown for an image id.
    /// </summary>
    static string UrlFor(Guid id) => $"/images/{id}";
}
