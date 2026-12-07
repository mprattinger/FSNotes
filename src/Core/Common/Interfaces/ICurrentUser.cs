namespace FSNotes.Core.Common.Interfaces;

/// <summary>
/// The user the current request works for. Until there is authentication (v2, Entra ID)
/// this is always the local user.
/// </summary>
public interface ICurrentUser
{
    string UserId { get; }
}
