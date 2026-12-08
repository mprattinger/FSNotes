using FSNotes.Core.Common.Interfaces;

namespace FSNotes.Core.Infrastructure.Users;

/// <summary>
/// v1 has no authentication: everything belongs to the local user.
/// </summary>
public sealed class LocalCurrentUser : ICurrentUser
{
    public const string LocalUserId = "local";

    public string UserId => LocalUserId;
}
