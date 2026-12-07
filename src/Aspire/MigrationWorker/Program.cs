using FSNotes.Core.Common.Interfaces;
using FSNotes.Core.Infrastructure.Clock;
using FSNotes.Web.Infrastructure.Persistence;
using MigrationWorker;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

builder.Services.AddTransient<IDateTimeProvider, DateTimeProvider>();

builder.AddNpgsqlDbContext<AppDbContext>("notesdb");

var host = builder.Build();
host.Run();
