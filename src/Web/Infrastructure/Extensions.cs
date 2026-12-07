using FSNotes.Web.Infrastructure.Persistence;

namespace FSNotes.Web.Infrastructure;

public static class Extensions
{
    public static TBuilder AddInfrastructure<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.AddPersistence();

        return builder;
    }
}