namespace FSNotes.Web.Infrastructure;

public static class Extensions
{
    public static TBuilder AddInfrastructure<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {

        return builder;
    }
}