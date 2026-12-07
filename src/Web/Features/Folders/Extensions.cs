using FSNotes.Core.Features.Folders;
using FSNotes.Web.Features.Folders.Services;

namespace FSNotes.Web.Features.Folders;

public static class Extensions
{
    public static TBuilder AddFolders<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddScoped<IFolderService, FolderService>();
        return builder;
    }
}
