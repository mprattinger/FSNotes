using FSNotes.Core.Infrastructure.Clock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FSNotes.Web.Infrastructure.Persistence;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=fake;Username=fake;Password=fake");

        var dtp = new DateTimeProvider();
        var contextAccessor = new HttpContextAccessor();

        return new AppDbContext(optionsBuilder.Options, dtp);
    }
}
