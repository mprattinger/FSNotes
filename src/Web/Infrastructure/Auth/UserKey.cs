using System.Security.Claims;
using Microsoft.Identity.Web;

namespace FSNotes.Web.Infrastructure.Auth;

/// <summary>
/// The one place that turns a signed-in Entra user into the <c>UserId</c> stored with every row.
/// <c>oid</c> alone is only unique within one tenant; the app is multi-tenant + personal accounts, so the key is
/// <c>{tid}:{oid}</c>.
/// </summary>
public static class UserKey
{
    public static string? TryFrom(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return null;

        //GetTenantId/GetObjectId accept both the short ("tid", "oid") and the mapped long claim types
        var tenantId = user.GetTenantId();
        var objectId = user.GetObjectId();

        if (string.IsNullOrWhiteSpace(tenantId) || string.IsNullOrWhiteSpace(objectId))
            return null;

        return $"{tenantId}:{objectId}".ToLowerInvariant();
    }

    public static string? DisplayName(ClaimsPrincipal? user) =>
        user?.FindFirst("name")?.Value ?? user?.Identity?.Name;
}
