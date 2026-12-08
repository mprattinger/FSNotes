using FSNotes.Core.Features.Notes;
using FSNotes.Web.Features.Notes.Services;

namespace FSNotes.Web.Features.Notes;

public static class Extensions
{
    public static TBuilder AddNotes<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddScoped<INoteService, NoteService>();
        return builder;
    }
}
