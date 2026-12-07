using Microsoft.Extensions.Hosting;

namespace FSNotes.Core;

public static class Extensions
{
    public static TBuilder AddCore<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {

        return builder;
    }
}
