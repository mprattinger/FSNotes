using FSNotes.Core.Common.Errors;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace FSNotes.Web.Features.Images.Processing;

public sealed record ProcessedImage(byte[] Data, string ContentType, int Width, int Height);

/// <summary>
/// Shrinks pasted images so the stored blobs stay small:
/// scale down to <see cref="ImageOptions.MaxDimension"/>, JPEG input stays JPEG (photos),
/// everything else becomes PNG (screenshots, transparency). Opaque images whose PNG is still too large fall back to JPEG.
/// </summary>
public sealed class ImageProcessor(IOptions<ImageOptions> options)
{
    private readonly ImageOptions _options = options.Value;

    public ProcessedImage Process(byte[] input)
    {
        if (input.Length == 0)
            throw new DomainException("The image is empty.");

        if (input.Length > _options.MaxUploadBytes)
            throw new DomainException($"The image is too large ({input.Length / 1024 / 1024.0:0.0} MB, max {_options.MaxUploadBytes / 1024 / 1024} MB).");

        using var codec = SKCodec.Create(new SKMemoryStream(input))
            ?? throw new DomainException("The pasted data is not a supported image.");
        var sourceFormat = codec.EncodedFormat;

        using var decoded = SKBitmap.Decode(codec)
            ?? throw new DomainException("The image could not be read.");

        using var bitmap = Shrink(decoded);

        var isPhoto = sourceFormat == SKEncodedImageFormat.Jpeg;
        if (isPhoto)
            return Encode(bitmap, SKEncodedImageFormat.Jpeg, _options.JpegQuality);

        var png = Encode(bitmap, SKEncodedImageFormat.Png, 100);
        if (png.Data.Length > _options.MaxBytes && IsOpaque(bitmap))
        {
            //Large opaque image (e.g. a photo pasted as PNG): JPEG is much smaller
            return Encode(bitmap, SKEncodedImageFormat.Jpeg, _options.JpegQuality);
        }

        return png;
    }

    /// <summary>
    /// Returns a new bitmap scaled to MaxDimension, or a copy of the source if it is small enough.
    /// </summary>
    private SKBitmap Shrink(SKBitmap source)
    {
        var max = Math.Max(source.Width, source.Height);
        if (max <= _options.MaxDimension)
            return source.Copy();

        var scale = (double)_options.MaxDimension / max;
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));

        var info = new SKImageInfo(width, height, source.ColorType, source.AlphaType);
        return source.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new DomainException("The image could not be resized.");
    }

    private static ProcessedImage Encode(SKBitmap bitmap, SKEncodedImageFormat format, int quality)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, quality)
            ?? throw new DomainException("The image could not be encoded.");

        var contentType = format == SKEncodedImageFormat.Jpeg ? "image/jpeg" : "image/png";
        return new ProcessedImage(data.ToArray(), contentType, bitmap.Width, bitmap.Height);
    }

    private static bool IsOpaque(SKBitmap bitmap)
    {
        if (bitmap.AlphaType == SKAlphaType.Opaque)
            return true;

        if (bitmap.ColorType is not (SKColorType.Rgba8888 or SKColorType.Bgra8888))
            return false;

        //Alpha is every 4th byte for 32-bit RGBA/BGRA
        var pixels = bitmap.GetPixelSpan();
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] != 255)
                return false;
        }

        return true;
    }
}
