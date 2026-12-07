using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FSNotes.Web.Infrastructure.Persistence;

public static class DbErrors
{
    /// <summary>
    /// True if the save failed because of a unique index (e.g. two notes with the same title in a folder).
    /// </summary>
    public static bool IsUniqueViolation(this DbUpdateException ex)
        => ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
