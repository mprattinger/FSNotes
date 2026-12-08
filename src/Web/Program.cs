using FSNotes.Core;
using FSNotes.Web.Infrastructure; // the Core infrastructure is added by AddCore()
using FSNotes.UI;
using FSNotes.Web.Common;
using FSNotes.Web.Common.Layout;
using FSNotes.Web.Features;
using FSNotes.Web.Infrastructure.Auth;
using Extensions = FSNotes.UI.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.AddCommon();
builder.AddFeatures();
builder.AddInfrastructure();

builder.AddCore();
builder.AddUI();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
// HTML status pages are for the browser only: API clients must get the plain 401/403/404.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.UseStaticFiles();

app.MapStaticAssets().AllowAnonymous();
app.MapAuthEndpoints();
app.MapFeatures();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Extensions).Assembly);

app.Run();
