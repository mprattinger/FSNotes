# Implementation log – Entra ID authentication (WP1)

Running log for [AuthPlan.md](AuthPlan.md). Branch: `feature/entra-auth`.

Markers:
- **❓ Question** – needs your answer; I picked a default and continued.
- **📝 Note** – decision I made or something worth knowing; no action needed unless you disagree.
- **⚠️ Issue** – found a problem that is not (fully) solved.

## Status
All WP1 work items are implemented. The build is clean and the tests pass (74, including the new `AuthTests`). Nothing is committed yet.

**Not yet tested with a real sign-in:** there is no app registration yet. The app was started with a dummy client id against the dev Postgres, and these checks passed:

| Request | Result |
|---|---|
| `/`, `/images/{id}`, unknown pages | 302 → `login.microsoftonline.com/common/…`, `response_type=id_token` (no secret needed) |
| `/authentication/login?returnUrl=/x` | 302 → Microsoft login |
| `/access-denied` (anonymous) | 200, "You are not signed in" |
| `/_framework/blazor.web.js` | 200 (static assets are anonymous) |
| `/api/me` without a token | **401** (no redirect) |
| `/api/me` and `/images/{id}` with an invalid bearer token | 401 |
| `POST /authentication/logout` while signed out | 302 → login (needs a signed-in user) |
| `data_protection_keys` | key row written on first use |

The `AddDataProtectionKeys` migration was applied to the dev database. The MigrationWorker would have done the same on the next Aspire start.

## Next steps for you
1. Create the two app registrations ([AuthPlan.md → Entra portal setup](AuthPlan.md#entra-portal-setup)).
2. Put the FSNotes client id into `src/Web/appsettings.json` → `AzureAd:ClientId`.
3. Reset the dev data: delete the `notes-data` volume, or run `DELETE FROM … WHERE user_id = 'local'`. With real users the old rows are invisible anyway.
4. Run the AppHost and sign in. You land on `/access-denied`, which shows your user key. Add it with:
   ```
   dotnet user-secrets --project src/Web set "Auth:AllowedUsers:0" "<tid>:<oid>"
   ```
   Then sign in again.
5. Run the manual checks in [AuthPlan.md → Testing](AuthPlan.md#testing).

## Notes
- 📝 **Status code pages skip `/api`.** `UseStatusCodePagesWithReExecute("/not-found")` re-executed the API's empty 401 as the `/not-found` page. That page needs a signed-in user, so the API answered with a login redirect. It now runs only for non-`/api` paths.
- 📝 **Access denied and Error render as static SSR** (`[ExcludeFromInteractiveRouting]`, render mode chosen in `App.razor`). With a circuit there, a user who isn't allowlisted could navigate client-side into the app. The `/_blazor` hub also falls under the fallback policy, so such users can't open a circuit at all.
- 📝 **`AppDbContext.SaveChanges` (sync) is allowed again, but only without `Entity` changes.** Data protection stores its keys synchronously. User data still has to go through `SaveChangesAsync`.
- 📝 **`LocalCurrentUser` is gone.** The MigrationWorker and dotnet-ef use `SystemCurrentUser`, which throws if anything asks for the user. The web app's `ClaimsCurrentUser` throws when nobody is signed in (fail closed).
- 📝 **User keys are stored in lower case** (`UserKey`). The allowlist is compared case-insensitively and trimmed.
- 📝 **Forwarded headers:** set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` in the prod container. No code is needed; it trusts the forwarded headers from any proxy, which is fine as long as only NGINX can reach the container.
- 📝 **Unknown `/api/*` paths without a token** redirect to the login page (fallback policy, no endpoint). With a bearer token they return 401. Harmless; it can be tightened when the real API groups come.
- ⚠️ **MAUI app:** `MainLayout` now contains `UserMenu` (`AuthorizeView`), which needs a cascading `AuthenticationState`. The MAUI app was already broken at runtime (no service registrations, see the storage log). The MAUI WP has to add `AddCascadingAuthenticationState()` and an MSAL-based `AuthenticationStateProvider`.
