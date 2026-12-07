using FSNotes.Core.Common.Interfaces;
using FSNotes.Core.Infrastructure.Clock;
using FSNotes.Core.Infrastructure.Users;
using FSNotes.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using MigrationWorker;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
builder.Services.AddSingleton<ICurrentUser, LocalCurrentUser>();

// AppDbContext takes extra constructor parameters (clock, current user), so it cannot use
// the pooled registration of AddNpgsqlDbContext. Register it normally and let Aspire enrich it.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("notesdb")));
builder.EnrichNpgsqlDbContext<AppDbContext>();

var host = builder.Build();
host.Run();
