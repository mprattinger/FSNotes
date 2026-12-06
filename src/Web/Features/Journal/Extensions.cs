using FSNotes.UI.Features.Journal.Services;
using FSNotes.Web.Features.Journal.Services;

namespace FSNotes.Web.Features.Journal;

public static class Extensions
{
    public static TBuilder AddJournal<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        //Singleton: all entries live in one file, the service serializes access to it.
        builder.Services.AddSingleton<IJournalService, JournalService>();
        return builder;
    }
}
