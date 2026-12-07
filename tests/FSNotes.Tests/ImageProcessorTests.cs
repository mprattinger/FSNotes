using FSNotes.Core.Common.Errors;
using FSNotes.Web.Features.Images;
using FSNotes.Web.Features.Images.Processing;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace FSNotes.Tests;

public class ImageProcessorTests
{
    private static ImageProcessor CreateProcessor(int maxDimension = 1920, int maxBytes = 2 * 1024 * 1024)
        => new(Options.Create(new ImageOptions { MaxDimension = maxDimension, MaxBytes = maxBytes }));

    private static byte[] CreateImage(int width, int height, SKEncodedImageFormat format, SKColor color)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(color);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }

    [Fact]
    public void Large_images_are_scaled_down_keeping_the_aspect_ratio()
    {
        var input = CreateImage(4000, 2000, SKEncodedImageFormat.Png, SKColors.CornflowerBlue);

        var result = CreateProcessor().Process(input);

        Assert.Equal(1920, result.Width);
        Assert.Equal(960, result.Height);
    }

    [Fact]
    public void Small_images_keep_their_size()
    {
        var input = CreateImage(300, 200, SKEncodedImageFormat.Png, SKColors.White);

        var result = CreateProcessor().Process(input);

        Assert.Equal(300, result.Width);
        Assert.Equal(200, result.Height);
        Assert.Equal("image/png", result.ContentType);
    }

    [Fact]
    public void Jpeg_stays_jpeg()
    {
        var input = CreateImage(300, 200, SKEncodedImageFormat.Jpeg, SKColors.Orange);

        var result = CreateProcessor().Process(input);

        Assert.Equal("image/jpeg", result.ContentType);
    }

    [Fact]
    public void Transparent_png_stays_png()
    {
        var input = CreateImage(300, 200, SKEncodedImageFormat.Png, SKColors.Transparent);

        var result = CreateProcessor(maxBytes: 1).Process(input);

        Assert.Equal("image/png", result.ContentType);
    }

    [Fact]
    public void Opaque_png_that_is_too_large_becomes_jpeg()
    {
        var input = CreateImage(300, 200, SKEncodedImageFormat.Png, SKColors.Red);

        var result = CreateProcessor(maxBytes: 1).Process(input);

        Assert.Equal("image/jpeg", result.ContentType);
    }

    [Fact]
    public void Non_images_are_rejected()
    {
        Assert.Throws<DomainException>(() => CreateProcessor().Process("not an image"u8.ToArray()));
    }

    [Fact]
    public void Empty_input_is_rejected()
    {
        Assert.Throws<DomainException>(() => CreateProcessor().Process([]));
    }
}
