using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Common.Errors;
using FSNotes.Core.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FSNotes.Web.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, IDateTimeProvider dateTimeProvider) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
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
                    //if (entry.Entity is not Tenant and not User)
                    //{
                    //    var tenantProperty = entry.Property(entity => entity.TenantId);
                    //    if (tenantProperty.CurrentValue == Guid.Empty)
                    //    {
                    //        tenantProperty.CurrentValue = await GetRequiredCurrentTenantIdAsync(cancellationToken);
                    //    }
                    //}

                    entry.Property(nameof(Entity.CreatedAt)).CurrentValue = utcNow;
                    entry.Property(nameof(Entity.UpdatedAt)).CurrentValue = utcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Property(nameof(Entity.UpdatedAt)).CurrentValue = utcNow;
                }
            }

            var result = await base.SaveChangesAsync(cancellationToken);

            return result;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException("Concurrency exception occured!", ex);
        }
    }
}
