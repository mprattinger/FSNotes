namespace FSNotes.Web.Features.Images.Storage;

/// <summary>
/// Image bytes stored by <see cref="DatabaseImageStore"/> (table image_contents).
/// </summary>
public class ImageContent
{
    public string StorageKey { get; set; } = string.Empty;

    public byte[] Data { get; set; } = [];
}
