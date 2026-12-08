namespace FSNotes.Web.Infrastructure.Auth;

/// <summary>
/// The <c>Auth</c> config section. Entra ID itself is configured in <c>AzureAd</c>.
/// </summary>
public sealed class AuthOptions
{
    public const string Section = "Auth";

    /// <summary>
    /// User keys (<c>{tid}:{oid}</c>, see <see cref="UserKey"/>) that may use the app. Everyone else can sign in
    /// but ends up on /access-denied, which shows their key. Empty = nobody.
    /// </summary>
    public List<string> AllowedUsers { get; set; } = [];
}
