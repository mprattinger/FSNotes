using FSNotes.Core.Common.Interfaces;
using FSNotes.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Identity.Web;

namespace FSNotes.Web.Infrastructure.Auth;

public static class Extensions
{
    private const string AzureAdSection = "AzureAd";

    public static TBuilder AddAuth<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        var azureAd = builder.Configuration.GetSection(AzureAdSection);
        if (string.IsNullOrWhiteSpace(azureAd["ClientId"]))
        {
            throw new InvalidOperationException(
                $"{AzureAdSection}:ClientId is not configured. Create the Entra app registration (see AuthPlan.md) and set the client id.");
        }

        builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.Section));

        //Authentication: cookie + OIDC for the browser, JwtBearer for API clients, "Smart" picks one per request
        var authentication = builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = AuthSchemes.Smart;
            options.DefaultChallengeScheme = AuthSchemes.Smart;
        });
        authentication.AddMicrosoftIdentityWebApp(azureAd, OpenIdConnectDefaults.AuthenticationScheme, CookieAuthenticationDefaults.AuthenticationScheme);
        authentication.AddMicrosoftIdentityWebApi(azureAd, AuthSchemes.Bearer);
        authentication.AddPolicyScheme(AuthSchemes.Smart, "Cookie or bearer", options =>
        {
            options.ForwardDefaultSelector = context => AuthSchemes.Select(context.Request);
        });

        builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
        {
            //Not signed in → Microsoft login; signed in but not allowed → our page
            options.ForwardChallenge = OpenIdConnectDefaults.AuthenticationScheme;
            options.AccessDeniedPath = "/access-denied";
        });

        //Authorization: everything needs an allowlisted user unless an endpoint says otherwise
        builder.Services.AddSingleton<IAuthorizationHandler, AllowedUserHandler>();

        var appUser = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new AllowedUserRequirement())
            .Build();

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.AppUser, appUser)
            .AddPolicy(AuthPolicies.Api, policy => policy
                .AddAuthenticationSchemes(AuthSchemes.Bearer)
                .RequireAuthenticatedUser()
                .AddRequirements(new AllowedUserRequirement())
                .RequireScope(AuthPolicies.ApiScope))
            .SetFallbackPolicy(appUser);

        builder.Services.AddCascadingAuthenticationState();

        //The current user, per request or circuit
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<UserCircuitAccessor>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, UserCircuitHandler>());
        builder.Services.AddScoped<ICurrentUser, ClaimsCurrentUser>();

        //Keys for the auth cookie and antiforgery live in Postgres, so a container restart doesn't sign everyone out
        builder.Services.AddDataProtection()
            .SetApplicationName("FSNotes")
            .PersistKeysToDbContext<AppDbContext>();

        return builder;
    }

    /// <summary>
    /// GET /authentication/login?returnUrl= starts a sign-in (with account picker), POST /authentication/logout
    /// signs out of the app and of Entra ID.
    /// </summary>
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/authentication");

        group.MapGet("/login", (string? returnUrl) =>
            TypedResults.Challenge(
                new OpenIdConnectChallengeProperties { RedirectUri = LocalUrl(returnUrl), Prompt = "select_account" },
                [OpenIdConnectDefaults.AuthenticationScheme]))
            .AllowAnonymous();

        //Any signed-in user may sign out, also one who is not on the allowlist. Form binding = antiforgery checked.
        group.MapPost("/logout", ([FromForm] string? returnUrl) =>
            TypedResults.SignOut(
                new AuthenticationProperties { RedirectUri = LocalUrl(returnUrl) },
                [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]))
            .RequireAuthorization(policy => policy.RequireAuthenticatedUser());

        return app;
    }

    /// <summary>
    /// Only redirects inside this app (no open redirects).
    /// </summary>
    public static string LocalUrl(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl) || !returnUrl.StartsWith('/') || returnUrl.StartsWith("//") || returnUrl.StartsWith("/\\"))
            return "/";

        return returnUrl;
    }
}
