using FSNotes.Core.Features.Images;
using FSNotes.Web.Features.Images.Processing;
using FSNotes.Web.Features.Images.Services;
using FSNotes.Web.Features.Images.Storage;
using Microsoft.Net.Http.Headers;

namespace FSNotes.Web.Features.Images;

public static class Extensions
{
    public static TBuilder AddImages<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.Configure<ImageOptions>(builder.Configuration.GetSection(ImageOptions.Section));
        builder.Services.AddSingleton<ImageProcessor>();

        //Swap this registration to move image bytes to a storage service
        builder.Services.AddScoped<IImageStore, DatabaseImageStore>();
        builder.Services.AddScoped<IImageService, ImageService>();

        return builder;
    }

    /// <summary>
    /// GET /images/{id}: serves stored images. Images never change (a new paste gets a new id), so they can be cached for long.
    /// </summary>
    public static IEndpointRouteBuilder MapImages(this IEndpointRouteBuilder app)
    {
        app.MapGet("/images/{id:guid}", async (Guid id, IImageService images, HttpContext http, CancellationToken ct) =>
        {
            var image = await images.OpenReadAsync(id, ct);
            if (image is null)
                return Results.NotFound();

            http.Response.Headers[HeaderNames.CacheControl] = "private, max-age=31536000, immutable";
            return Results.Stream(image.Data, image.ContentType);
        });

        return app;
    }
}
