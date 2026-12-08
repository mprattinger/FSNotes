using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace FSNotes.Web.Infrastructure.Auth;

public static class AuthSchemes
{
    /// <summary>
    /// The default scheme: forwards to bearer when the request carries a bearer token (API clients, later the
    /// MAUI app), otherwise to the sign-in cookie (the browser).
    /// </summary>
    public const string Smart = "Smart";

    public const string Bearer = JwtBearerDefaults.AuthenticationScheme;
    public const string Cookies = CookieAuthenticationDefaults.AuthenticationScheme;

    public static string Select(HttpRequest request) =>
        request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? Bearer
            : Cookies;
}

public static class AuthPolicies
{
    /// <summary>
    /// Signed in (cookie or bearer) and on the allowlist. The fallback policy, so every endpoint needs it unless
    /// it says otherwise.
    /// </summary>
    public const string AppUser = "AppUser";

    /// <summary>
    /// <see cref="AppUser"/> through a bearer token that carries the <see cref="ApiScope"/> scope. Used by /api.
    /// </summary>
    public const string Api = "Api";

    /// <summary>
    /// The delegated scope the FSNotes app registration exposes (api://{client-id}/access_as_user).
    /// </summary>
    public const string ApiScope = "access_as_user";
}
