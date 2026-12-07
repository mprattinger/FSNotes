using FSNotes.Web.Features.Folders;
using FSNotes.Web.Features.Images;
using FSNotes.Web.Features.Journal;
using FSNotes.Web.Features.Notes;

namespace FSNotes.Web.Features;

public static class Extensions
{
    public static TBuilder AddFeatures<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.AddFolders();
        builder.AddNotes();
        builder.AddJournal();
        builder.AddImages();

        return builder;
    }

    public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder app)
    {
        app.MapImages();

        return app;
    }
}
