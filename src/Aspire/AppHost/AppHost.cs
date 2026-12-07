var builder = DistributedApplication.CreateBuilder(args);

var env = builder.AddDockerComposeEnvironment("notesenv");

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("notes-data")
    .WithLifetime(ContainerLifetime.Persistent) // keep the container running between application runs
    ;

postgres.WithPgAdmin(c =>
{
    c.WithHostPort(5433);
})
    .WithLifetime(ContainerLifetime.Persistent);

var database = postgres.AddDatabase("notesdb");

var worker = builder.AddDotnetProject("migrationworker", "../MigrationWorker/MigrationWorker.csproj")
    .WaitFor(database)
    .WithReference(database);

builder.AddDotnetProject("web", "../../Web/FSNotes.Web.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WaitForCompletion(worker);

builder.Build().Run();
