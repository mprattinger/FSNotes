using FSNotes.Core.Common.Interfaces;

namespace FSNotes.Web.Infrastructure.Persistence;

/// <summary>
/// For contexts that run migrations only (MigrationWorker, dotnet-ef). They never read or write user data, so
/// asking for the user is a bug.
/// </summary>
public sealed class SystemCurrentUser : ICurrentUser
{
    public string UserId => throw new InvalidOperationException("This AppDbContext is for migrations only and has no user.");
}
