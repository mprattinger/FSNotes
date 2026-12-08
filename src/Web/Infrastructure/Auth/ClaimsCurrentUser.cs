using System.Security.Claims;
using FSNotes.Core.Common.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace FSNotes.Web.Infrastructure.Auth;

/// <summary>
/// The user of the current HTTP request or Blazor circuit. Fails closed: without a signed-in user there is no
/// <see cref="UserId"/>, so nothing can be read or written for "nobody".
/// </summary>
public sealed class ClaimsCurrentUser(IHttpContextAccessor httpContextAccessor, UserCircuitAccessor circuitAccessor) : ICurrentUser
{
    public string UserId =>
        //Inside a circuit the HttpContext must not be used; the circuit handler keeps the user up to date there.
        UserKey.TryFrom(circuitAccessor.User ?? httpContextAccessor.HttpContext?.User)
        ?? throw new InvalidOperationException("There is no signed-in user with tenant and object id claims.");
}

/// <summary>
/// Holds the user of the Blazor circuit this scope belongs to. Null outside of circuits.
/// </summary>
public sealed class UserCircuitAccessor
{
    public ClaimsPrincipal? User { get; set; }
}

/// <summary>
/// Copies the circuit's authentication state into <see cref="UserCircuitAccessor"/> (the documented pattern for
/// "access the user in services" with Blazor Server).
/// </summary>
internal sealed class UserCircuitHandler(AuthenticationStateProvider authenticationStateProvider, UserCircuitAccessor accessor)
    : CircuitHandler, IDisposable
{
    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        authenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        accessor.User = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
    }

    public override async Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        accessor.User = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> task)
    {
        _ = UpdateAsync(task);
    }

    private async Task UpdateAsync(Task<AuthenticationState> task)
    {
        try
        {
            accessor.User = (await task).User;
        }
        catch
        {
            //A failed state update: no user rather than a stale one
            accessor.User = null;
        }
    }

    public void Dispose()
    {
        authenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
    }
}
