using FSNotes.Core.Common.Interfaces;
using FSNotes.Core.Infrastructure.Clock;
using FSNotes.Core.Infrastructure.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FSNotes.Core.Infrastructure;

public static class Extensions
{
    public static TBuilder AddInfrastructure<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        builder.Services.AddSingleton<ICurrentUser, LocalCurrentUser>();

        return builder;
    }
}
