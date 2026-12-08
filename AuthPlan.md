# Entra ID authentication – implementation plan (WP1)

## Goal
Protect FSNotes with **Microsoft Entra ID**:
- **Web:** OpenID Connect sign-in for the Blazor Server app. The whole app requires sign-in.
- **API:** JWT bearer validation for the HTTP endpoints, ready for the MAUI client (a later WP).

This is the first item of the v2 backlog in `StoragePlan.md`.

### Scope of WP1
**In**
- Entra app registrations.
- Cookie + OIDC sign-in, sign-out, user shown in the layout.
- Bearer auth for `/api/*`, and `/images/{id}` accepting cookie **or** bearer.
- One probe endpoint `GET /api/me`.
- A per-user `ICurrentUser`.
- An allowlist.
- Forwarded headers and data-protection keys, both needed for hosting behind NGINX.

**Out**
- The real `/api/tree|folders|notes|journal|images` endpoints.
- `FSNotes.Client` and the MAUI sign-in (MSAL).
- Images in the MAUI WebView.
- Calling Microsoft Graph.

## Where we are (main @ 1fcc334)
- `ICurrentUser` (Core) is registered as a **singleton** `LocalCurrentUser` returning `"local"` (`src/Core/Infrastructure/Extensions.cs`).
- `AppDbContext` stamps `UserId` on insert and filters every query by `UserId == currentUser.UserId`. The column is `text(200)`.
- `AppDbContext` comes from a **scoped** `IDbContextFactory`, so it resolves `ICurrentUser` from the request scope or the circuit scope. Making `ICurrentUser` scoped is therefore enough.
- `Routes` runs with `@rendermode="InteractiveServer"` globally. `HttpContext` is **not** available inside the circuit.
- The only HTTP endpoint is `GET /images/{id}` (`src/Web/Features/Images/Extensions.cs`).
- The `MigrationWorker` registers its own `LocalCurrentUser`. Migrations don't need a real user.

## Architecture decisions
| Topic | Decision |
|---|---|
| Audience | **Multi-tenant + personal Microsoft accounts** (`signInAudience = AzureADandPersonalMicrosoftAccount`). Authority `https://login.microsoftonline.com/common/v2.0`. Microsoft.Identity.Web validates the multi-tenant issuer |
| Who may use it | **Allowlist** `Auth:AllowedUsers` (config, a list of user keys). Anyone can authenticate, but only listed users pass the authorization policy. Others land on `/access-denied`, which shows their user key so it can be copied into the config. Allowlisting by email is **not** used: `email`/`preferred_username` are not reliably verified for multi-tenant/MSA |
| User key | `UserId = "{tid}:{oid}"` (e.g. `9188040d-…:00000000-…`). `oid` alone is only unique **within one tenant**, and with multi-tenant + MSA two tenants could collide. Both claims are present in ID tokens and v2 access tokens. Microsoft.Identity.Web's `GetTenantId()` / `GetObjectId()` handle the long claim URIs |
| App registrations | **One registration "FSNotes"** for Web + API: Web platform for OIDC sign-in, and **Expose an API** with the scope `access_as_user`. A second **public client "FSNotes Client"** is created now so the API can be tested, and the MAUI app reuses it later |
| Web credential | Sign-in only, no downstream API calls → **no client secret** in WP1. OIDC uses the ID token (form_post), so "ID tokens" is enabled on the registration. If a later WP calls Graph, switch to the code flow with a certificate or secret |
| Library | `Microsoft.Identity.Web`: `AddMicrosoftIdentityWebApp` (cookie + OIDC) **and** `AddMicrosoftIdentityWebApi` (JwtBearer) on the same `AuthenticationBuilder`, both reading the `AzureAd` section |
| Scheme selection | Default scheme = a **policy scheme "Smart"**: if the request has `Authorization: Bearer …` → `JwtBearer`, else → `Cookies`. So `/images/{id}` works for the browser (cookie) and later for MAUI (bearer). `/api/*` endpoints set `JwtBearer` explicitly, so they return **401** and never redirect to the login page |
| Authorization | Policy **`AppUser`** = authenticated + `AllowedUserRequirement` (checks `tid:oid` against `Auth:AllowedUsers`). It is the **fallback policy**, so every endpoint and page requires it unless marked `[AllowAnonymous]`. The API group adds `RequireScope("access_as_user")` on top |
| Anonymous endpoints | `/access-denied`, `/Error`, `/not-found`, the `/authentication/*` endpoints, static assets (`MapStaticAssets().AllowAnonymous()`), and the health endpoints from ServiceDefaults |
| Blazor | `AddCascadingAuthenticationState()`, `AuthorizeRouteView` in `Routes.razor`. Sign-in/sign-out are minimal endpoints: `GET /authentication/login?returnUrl=` (challenge) and `POST /authentication/logout` (antiforgery, signs out Cookies + OIDC), following the pattern of the official *BlazorWebAppOidc* sample. No MVC / `AddMicrosoftIdentityUI` |
| `ICurrentUser` | **Scoped** `ClaimsCurrentUser` in Web: reads `IHttpContextAccessor.HttpContext?.User` for HTTP requests (API, images, the prerender). In the circuit it reads the user from a `UserCircuitAccessor` that a `CircuitHandler` fills from `AuthenticationStateProvider` (the documented pattern for "user in services" with Blazor Server). **It fails closed:** with no authenticated user, `UserId` throws instead of returning `"local"` |
| `"local"` data | **Thrown away.** Dev data only. Reset the `notes-data` volume (or `DELETE … WHERE user_id = 'local'`). No code |
| Dev | **Always real Entra**, no bypass. Dev uses the same registration with `https://localhost:7252` redirect URIs |
| Prod | `https://notes.mprattinger.com` behind NGINX → forwarded headers (X-Forwarded-For/Proto), so the redirect URI is built with `https`. Enabled in the container with `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (built into ASP.NET Core, no code); NGINX must send `X-Forwarded-Proto`. **Data-protection keys** are stored in Postgres (`Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`). Without that, every container restart invalidates the auth cookies and antiforgery tokens |

## Entra portal setup
Do this in **entra.microsoft.com → Identity → Applications → App registrations**, in your tenant. The tenant only *hosts* the registrations. Users from any tenant or MSA can still sign in.

### 1. Registration "FSNotes" (web app + API)
1. **New registration**
   - Name: `FSNotes`
   - Supported account types: **Accounts in any organizational directory and personal Microsoft accounts**
   - Redirect URI: platform **Web**, `https://localhost:7252/signin-oidc`
2. On **Overview**, copy the **Application (client) ID**. It goes into `AzureAd:ClientId`.
3. Under **Authentication**:
   - Web redirect URIs (the `signout-callback-oidc` ones are where Entra returns after sign-out):
     - `https://localhost:7252/signin-oidc`
     - `https://localhost:7252/signout-callback-oidc`
     - `https://notes.mprattinger.com/signin-oidc`
     - `https://notes.mprattinger.com/signout-callback-oidc`
   - Front-channel logout URL: `https://notes.mprattinger.com/signout-oidc`
   - Implicit grant and hybrid flows: tick **ID tokens**. Leave **Access tokens** unticked.
   - Allow public client flows: **No**
4. **Expose an API**
   - Application ID URI: **Add**, and accept the default `api://<client-id>`. For multi-tenant apps this must be `api://<id>` or a verified domain.
   - **Add a scope:**
     - Scope name: `access_as_user`
     - Who can consent: **Admins and users**
     - Admin consent display name: `Access FSNotes`
     - Admin consent description: `Allows the app to access FSNotes as the signed-in user`
     - User consent display name/description: the same text
     - State: Enabled
5. **Manifest:** check that `requestedAccessTokenVersion` (`accessTokenAcceptedVersion` in the old manifest view) is **2**. Personal accounts require v2 tokens. The portal usually sets it for this account type, but verify it.
6. **API permissions:** keep the default `Microsoft Graph → User.Read`, or replace it with `openid`, `profile`, `offline_access`. No admin consent is needed.
7. **Certificates & secrets:** nothing in WP1.

### 2. Registration "FSNotes Client" (public client: API testing now, MAUI later)
1. **New registration**
   - Name: `FSNotes Client`
   - Account types: same as above (**any org directory + personal**)
   - No redirect URI yet
2. **Authentication → Add a platform → Mobile and desktop applications**, with these redirect URIs:
   - `http://localhost` (MSAL desktop / test tools)
   - `https://oauth.pstmn.io/v1/callback` (only if you test with Postman)
   - The MAUI-specific URI `msal<client-id>://auth` is added in the MAUI WP.
3. **API permissions → Add → My APIs → FSNotes → Delegated → `access_as_user`**
4. Back in **FSNotes → Expose an API → Authorized client applications → Add**, enter the **FSNotes Client** client ID and tick `api://<FSNotes-id>/access_as_user`. Users then don't get a separate consent prompt for the API.

### 3. Values for the app
`src/Web/appsettings.json` (not secret):
```json
"AzureAd": {
  "Instance": "https://login.microsoftonline.com/",
  "TenantId": "common",
  "ClientId": "<FSNotes client id>",
  "CallbackPath": "/signin-oidc",
  "SignedOutCallbackPath": "/signout-callback-oidc"
}
```
The API scope name `access_as_user` is a constant in code (`AuthPolicies.ApiScope`). The app refuses to start while `AzureAd:ClientId` is empty.

`Auth:AllowedUsers` (a list of `tid:oid`) is set in **user-secrets** for dev and as environment variables in prod (`Auth__AllowedUsers__0=…`). Your first sign-in shows your key on `/access-denied`.
- Personal MSA accounts always have `tid = 9188040d-6c67-4c5b-b112-36a304b66dad`.

## Work items
1. **Packages and config**
   - Add `Microsoft.Identity.Web` and `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` to `FSNotes.Web`.
   - Add the `AzureAd` section and an `AuthOptions` class (`AllowedUsers`).
2. **`src/Web/Infrastructure/Auth/`** (new):
   - `Extensions.AddAuth()`: Identity.Web web app + web API, the Smart policy scheme, the `AppUser` policy as fallback, `AllowedUserHandler`, cookie `AccessDeniedPath = /access-denied`, forwarded headers, data protection.
   - `UserKey.From(ClaimsPrincipal)` → `"{tid}:{oid}"`, which is the single place that builds the key.
   - `ClaimsCurrentUser`, `UserCircuitAccessor` and `UserCircuitHandler` (scoped). Register `ICurrentUser` as **scoped** in Web.
   - `MapAuthEndpoints()`: `/authentication/login` and `/authentication/logout`.
3. **Core:** remove the `ICurrentUser` registration from `Core/Infrastructure/Extensions.cs`, so each host registers its own. Move `LocalCurrentUser` to the MigrationWorker and rename it `SystemCurrentUser`. Update the doc comment on `ICurrentUser`.
4. **Data protection:** add a `DataProtectionKeys` DbSet to `AppDbContext` (it is not an `Entity`, so it gets no user filter). Add the migration `AddDataProtectionKeys`.
5. **Pipeline** (`Program.cs`):
   - Order: `UseForwardedHeaders` → … → `UseAuthentication` → `UseAuthorization` → `UseAntiforgery`.
   - Call `MapStaticAssets().AllowAnonymous()`.
6. **API:**
   - Add a `/api` route group with `.RequireAuthorization(p => p.AddAuthenticationSchemes(JwtBearer).Combine(AppUser).RequireScope("access_as_user"))`.
   - Add `GET /api/me` → `{ userId, name, tenantId }`.
   - `/images/{id}` stays where it is and uses the Smart scheme plus `AppUser`.
7. **Blazor UI:**
   - Add `AuthorizeRouteView` in `Routes.razor`, with a `NotAuthorized` → redirect to login.
   - Add an `[AllowAnonymous]` `AccessDenied.razor` page in Web. It shows "not allowed" plus the user key, and a sign-out button.
   - In `MainLayout`, show the user's name and a sign-out form (POST, antiforgery) at the bottom of the sidebar. `MainLayout` lives in `FSNotes.UI`, so use `AuthorizeView` and a form that posts to a URL. This keeps UI free of Web dependencies, and MAUI can supply its own endpoint later.
8. **Reset dev data:** delete the `notes-data` volume (or run the SQL delete) once.
9. **Docs:**
   - Update the v2 backlog in `StoragePlan.md`: item 1 points here, the `"local"` reassignment is dropped, and `oid` becomes `tid:oid`.
   - Add an entry to `ImplementationLog.md`.

## Testing
- **Unit tests** (`tests/FSNotes.Tests`):
  - `UserKey.From`: tid+oid, and missing claims → throws.
  - `AllowedUserHandler`: listed, not listed, empty list → nobody.
  - The Smart scheme selector: bearer header → JwtBearer, no header → Cookies.
- **Manual checks, dev:**
  1. Opening the app redirects to Microsoft. After sign-in with an allowlisted account, the journal loads and new rows carry `tid:oid`.
  2. A second account (or a personal MSA that isn't listed) lands on `/access-denied`.
  3. Sign-out works.
  4. `/api/me` with no token → 401 (no redirect).
  5. `/api/me` with a token from "FSNotes Client" (Postman auth code + PKCE, scope `api://<id>/access_as_user`) → 200.
  6. `/images/{id}` with the browser cookie → 200.
  7. Data isolation: two allowlisted accounts don't see each other's notes.

## Decisions
1. Multi-tenant + personal MSA. Access is limited by a **`tid:oid` allowlist** in config.
2. User key = **`{tid}:{oid}`**.
3. **One** server registration (Web + API, scope `access_as_user`), plus a public client registration for testing and MAUI.
4. The **whole app** requires sign-in. Sign-out is in the sidebar.
5. WP1 API = auth infrastructure, `/images` (cookie or bearer), and `GET /api/me`.
6. Existing `"local"` data is **discarded**.
7. Dev always uses **real Entra**, with no bypass.
8. Prod URL is **`https://notes.mprattinger.com`** (NGINX). Forwarded headers and DB-stored data-protection keys are part of WP1.

## Open
- Confirm that Aspire starts `web` on `https://localhost:7252` (from `launchSettings.json`). If it assigns a different port, register that redirect URI too, or pin the port in the AppHost.
- Images inside the MAUI WebView (signed URLs vs. request interception) are still decided in the MAUI WP.
