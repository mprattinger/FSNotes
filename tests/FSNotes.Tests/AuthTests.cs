using System.Security.Claims;
using FSNotes.Web.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace FSNotes.Tests;

public class AuthTests
{
    private const string Tid = "9188040D-6C67-4C5B-B112-36A304B66DAD";
    private const string Oid = "00000000-0000-0000-66F3-3332ECA7EA81";
    private const string Key = "9188040d-6c67-4c5b-b112-36a304b66dad:00000000-0000-0000-66f3-3332eca7ea81";

    private static ClaimsPrincipal User(params (string Type, string Value)[] claims) =>
        new(new ClaimsIdentity(claims.Select(c => new Claim(c.Type, c.Value)), authenticationType: "test"));

    [Fact]
    public void UserKey_is_tenant_and_object_id_lower_case()
    {
        Assert.Equal(Key, UserKey.TryFrom(User(("tid", Tid), ("oid", Oid))));
    }

    [Fact]
    public void UserKey_reads_the_mapped_long_claim_types()
    {
        var user = User(
            ("http://schemas.microsoft.com/identity/claims/tenantid", Tid),
            ("http://schemas.microsoft.com/identity/claims/objectidentifier", Oid));

        Assert.Equal(Key, UserKey.TryFrom(user));
    }

    [Fact]
    public void UserKey_is_null_without_tenant_or_object_id()
    {
        Assert.Null(UserKey.TryFrom(User(("oid", Oid))));
        Assert.Null(UserKey.TryFrom(User(("tid", Tid))));
    }

    [Fact]
    public void UserKey_is_null_for_anonymous_users()
    {
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tid", Tid), new Claim("oid", Oid)]));

        Assert.Null(UserKey.TryFrom(anonymous));
        Assert.Null(UserKey.TryFrom(null));
    }

    [Theory]
    [InlineData(new[] { Key }, true)]
    [InlineData(new[] { " 9188040D-6C67-4C5B-B112-36A304B66DAD:00000000-0000-0000-66F3-3332ECA7EA81 " }, true)]
    [InlineData(new[] { "other:user" }, false)]
    [InlineData(new string[0], false)]
    public async Task AllowedUserHandler_only_lets_listed_users_in(string[] allowed, bool expected)
    {
        var handler = new AllowedUserHandler(new StaticOptionsMonitor(new AuthOptions { AllowedUsers = [.. allowed] }));
        var context = new AuthorizationHandlerContext([new AllowedUserRequirement()], User(("tid", Tid), ("oid", Oid)), null);

        await handler.HandleAsync(context);

        Assert.Equal(expected, context.HasSucceeded);
    }

    [Theory]
    [InlineData("Bearer abc", AuthSchemes.Bearer)]
    [InlineData("bearer abc", AuthSchemes.Bearer)]
    [InlineData("Basic abc", AuthSchemes.Cookies)]
    [InlineData(null, AuthSchemes.Cookies)]
    public void Smart_scheme_picks_bearer_only_for_bearer_tokens(string? authorization, string expected)
    {
        var http = new DefaultHttpContext();
        if (authorization is not null)
            http.Request.Headers.Authorization = authorization;

        Assert.Equal(expected, AuthSchemes.Select(http.Request));
    }

    [Theory]
    [InlineData("/notes/1?x=2", "/notes/1?x=2")]
    [InlineData(null, "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData(@"/\evil.example", "/")]
    public void Return_urls_stay_inside_the_app(string? returnUrl, string expected)
    {
        Assert.Equal(expected, Extensions.LocalUrl(returnUrl));
    }

    private sealed class StaticOptionsMonitor(AuthOptions value) : IOptionsMonitor<AuthOptions>
    {
        public AuthOptions CurrentValue => value;
        public AuthOptions Get(string? name) => value;
        public IDisposable? OnChange(Action<AuthOptions, string?> listener) => null;
    }
}
