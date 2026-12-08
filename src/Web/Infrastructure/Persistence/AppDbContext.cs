using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Common.Errors;
using FSNotes.Core.Common.Interfaces;
using FSNotes.Core.Features.Folders.Domain;
using FSNotes.Core.Features.Images.Domain;
using FSNotes.Core.Features.Journal.Domain;
using FSNotes.Core.Features.Notes.Domain;
using FSNotes.Web.Features.Images.Storage;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FSNotes.Web.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, IDateTimeProvider dateTimeProvider, ICurrentUser currentUser) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Image> Images => Set<Image>();

    /// <summary>
    /// Bytes of the database image store. Not an aggregate, only used by <see cref="DatabaseImageStore"/>.
    /// </summary>
    public DbSet<ImageContent> ImageContents => Set<ImageContent>();

    /// <summary>
    /// ASP.NET Core data-protection keys (auth cookie, antiforgery). Not user data, so no user filter.
    /// </summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <summary>
    /// Used by the global query filter: every query only sees the current user's data.
    /// </summary>
    private string CurrentUserId => currentUser.UserId;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        //Configured here (not at registration) so the web app, the migration worker and the design-time factory
        //always build the same model.
        optionsBuilder.UseSnakeCaseNamingConvention();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        //Conventions for all entities: user, concurrency token, timestamps, per-user query filter
        var configure = typeof(AppDbContext).GetMethod(nameof(ConfigureEntity), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)).ToList())
        {
            configure.MakeGenericMethod(entityType.ClrType).Invoke(this, [modelBuilder]);
        }
    }

    private void ConfigureEntity<T>(ModelBuilder modelBuilder) where T : Entity
    {
        var entity = modelBuilder.Entity<T>();

        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.UserId).IsRequired().HasMaxLength(200);
        entity.Property(e => e.Version).IsRowVersion();
        entity.HasQueryFilter(e => e.UserId == CurrentUserId);
        entity.HasIndex(e => e.UserId);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
    {
        try
        {
            var utcNow = dateTimeProvider.UtcDateTimeNow;

            foreach (var entry in ChangeTracker.Entries<Entity>())
            {
                if (entry.State == EntityState.Added)
                {
                    var userId = entry.Property(e => e.UserId);
                    if (string.IsNullOrEmpty(userId.CurrentValue))
                    {
                        userId.CurrentValue = currentUser.UserId;
                    }

                    entry.Property(nameof(Entity.CreatedAt)).CurrentValue = utcNow;
                    entry.Property(nameof(Entity.UpdatedAt)).CurrentValue = utcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Property(nameof(Entity.UpdatedAt)).CurrentValue = utcNow;
                }
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException("This item was changed somewhere else in the meantime.", ex);
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        //Data protection stores its keys synchronously. Everything that is user data must go through
        //SaveChangesAsync, which sets user and timestamps.
        if (ChangeTracker.Entries<Entity>().Any())
            throw new NotSupportedException("Use SaveChangesAsync, it sets user and timestamps.");

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }
}
