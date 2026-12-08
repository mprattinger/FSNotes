using FSNotes.Core.Common.Interfaces;
using FSNotes.Web.Infrastructure.Auth;
using Microsoft.Identity.Web;

namespace FSNotes.Web.Features.Account;

public static class Extensions
{
    /// <summary>
    /// GET /api/me: who the bearer token belongs to. Proves token validation, scope and allowlist end to end.
    /// </summary>
    public static IEndpointRouteBuilder MapAccountApi(this IEndpointRouteBuilder api)
    {
        api.MapGet("/me", (HttpContext http, ICurrentUser currentUser) => TypedResults.Ok(new MeDto(
            currentUser.UserId,
            UserKey.DisplayName(http.User),
            http.User.GetTenantId())));

        return api;
    }
}

public sealed record MeDto(string UserId, string? Name, string? TenantId);
