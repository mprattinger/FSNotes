using Microsoft.EntityFrameworkCore;

namespace FSNotes.Web.Infrastructure.Persistence;

public static class Extensions
{
    public static TBuilder AddPersistence<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        void configureDbContextOptions(DbContextOptionsBuilder options) =>
            options.UseNpgsql(builder.Configuration.GetConnectionString("notesdb"));

        // Register a scoped factory because AppDbContext depends on scoped services.
        builder.Services.AddDbContextFactory<AppDbContext>(
            configureDbContextOptions,
            ServiceLifetime.Scoped);

        // Attach Aspire's telemetry, logging, and health checks to AppDbContext.
        builder.EnrichNpgsqlDbContext<AppDbContext>();

        return builder;
    }
}