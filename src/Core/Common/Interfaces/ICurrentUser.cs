namespace FSNotes.Core.Common.Interfaces;

/// <summary>
/// The user the current request works for. In the web app this is the signed-in Entra ID user
/// (<c>{tid}:{oid}</c>); without one, <see cref="UserId"/> throws.
/// </summary>
public interface ICurrentUser
{
    string UserId { get; }
}
