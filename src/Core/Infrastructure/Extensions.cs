using FSNotes.Core.Common.Interfaces;
using FSNotes.Core.Infrastructure.Clock;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FSNotes.Core.Infrastructure;

public static class Extensions
{
    public static TBuilder AddInfrastructure<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddScoped<IDateTimeProvider, DateTimeProvider>();

        return builder;
    }
}
