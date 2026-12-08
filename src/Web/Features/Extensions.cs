using FSNotes.Web.Features.Account;
using FSNotes.Web.Features.Folders;
using FSNotes.Web.Features.Images;
using FSNotes.Web.Features.Journal;
using FSNotes.Web.Features.Notes;
using FSNotes.Web.Infrastructure.Auth;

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
        //Browser (cookie) or API client (bearer): covered by the fallback policy
        app.MapImages();

        //Bearer tokens with the access_as_user scope only: 401 instead of a login redirect
        var api = app.MapGroup("/api").RequireAuthorization(AuthPolicies.Api);
        api.MapAccountApi();

        return app;
    }
}
