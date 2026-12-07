using FSNotes.Core.Features.Journal;
using FSNotes.Web.Features.Journal.Services;

namespace FSNotes.Web.Features.Journal;

public static class Extensions
{
    public static TBuilder AddJournal<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddScoped<IJournalService, JournalService>();
        return builder;
    }
}
