using FSNotes.Core.Infrastructure.Clock;
using FSNotes.Core.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FSNotes.Web.Infrastructure.Persistence;

/// <summary>
/// Used by dotnet-ef at design time (migrations). No database connection is made.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=fake;Username=fake;Password=fake");

        return new AppDbContext(optionsBuilder.Options, new DateTimeProvider(), new LocalCurrentUser());
    }
}
