namespace FSNotes.Web.Features.Images;

/// <summary>
/// Limits for pasted images (configuration section "Images").
/// </summary>
public sealed class ImageOptions
{
    public const string Section = "Images";

    /// <summary>Longer side in pixels after shrinking. Smaller images are not enlarged.</summary>
    public int MaxDimension { get; set; } = 1920;

    /// <summary>Quality for photos re-encoded as JPEG (1-100).</summary>
    public int JpegQuality { get; set; } = 85;

    /// <summary>Maximum stored size after shrinking.</summary>
    public int MaxBytes { get; set; } = 2 * 1024 * 1024;

    /// <summary>Maximum size accepted before shrinking (protects the decoder).</summary>
    public int MaxUploadBytes { get; set; } = 20 * 1024 * 1024;
}
