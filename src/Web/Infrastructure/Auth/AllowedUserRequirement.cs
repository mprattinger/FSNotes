using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace FSNotes.Web.Infrastructure.Auth;

/// <summary>
/// The signed-in user must be listed in <see cref="AuthOptions.AllowedUsers"/>.
/// </summary>
public sealed class AllowedUserRequirement : IAuthorizationRequirement;

public sealed class AllowedUserHandler(IOptionsMonitor<AuthOptions> options) : AuthorizationHandler<AllowedUserRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, AllowedUserRequirement requirement)
    {
        var key = UserKey.TryFrom(context.User);
        if (key is not null && options.CurrentValue.AllowedUsers.Any(u => string.Equals(u.Trim(), key, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
