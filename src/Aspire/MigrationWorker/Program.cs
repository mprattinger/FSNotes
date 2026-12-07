using MigrationWorker;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

builder.AddNpgsqlDbContext<AppDbContext>("fsclubmoneydb");

var host = builder.Build();
host.Run();
