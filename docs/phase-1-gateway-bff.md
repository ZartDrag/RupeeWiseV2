# Phase 1 — Gateway BFF (OIDC + opaque session)

Status: implemented.

## Confirmed starting point

`Gateway` (`net8.0`, `https://localhost:7006`, `http://localhost:5064`) is a stateless YARP proxy:

- `Program.cs` authenticates incoming requests with `JwtBearer` against `http://localhost:8080/realms/Realm1`, audience `gateway-api`.
- YARP route `rupeewise-service-route` matches `/api/rupeewise/{**catch-all}`, policy `RequireAuth`, rewrites to `/api/{**catch-all}`, destination `https://localhost:7105`.
- `RupeeWise.Server` does not validate JWTs. The Gateway is the only token check today.
- Keycloak client `gateway-frontend` in `Gateway/realm-export.json` is public, redirect `http://localhost:3500/*`, PKCE in the browser via `gatewayui`.
- `UserMasters` (including `Password`) exists only as an EF model, repository, and the initial migration. No controller calls it. There is no production data.
- `Gateway/Middlewares/ExceptionHandlingMiddleware.cs` is unused and namespaced `RupeeWise.Server.Middlewares`. Leave it.
- Postgres connection string is already in `Gateway/appsettings.json` (`GatewayDb` on `localhost:5432`). Do not relocate that password in this phase.

`gatewayui` cannot survive the cutover: `SameSite=Strict` on a different origin will not send the session cookie. Retire it only after the BFF flow is verified.

## Decisions

1. **Session store: Postgres `ITicketStore`.** The browser cookie holds only the session key. The `AuthenticationTicket` (claims, access token, refresh token, id token) is serialized with `TicketSerializer`, protected with `IDataProtectionProvider` (`Gateway.AuthTickets.v1`), and stored in `AuthTickets`. A singleton store opens a DI scope per call because `GatewayDbContext` is scoped.
2. **Refresh races: `Duende.AccessTokenManagement.OpenIdConnect` 4.3.0** (Apache 2.0). It refreshes from the ticket and writes the new tokens back through sign-in, which updates `ITicketStore`. No separate `SemaphoreSlim`. Duende infers the token client from `DefaultChallengeScheme`, so that scheme stays the user OIDC handler. API 401s do not use it: the `RequireAuth` policy authenticates only the user cookie scheme, and the cookie handler returns 401 instead of redirecting for `/api` and `/bff`.
3. **No `offline_access`.** Keycloak already issues a refresh token for the code flow when the client attribute `use.refresh.tokens` is true (set it explicitly). Offline tokens would outlive logout. Checkpoint: after the first login, log only `refreshTokenPresent=true|false`. If it is false, add the `offline_access` scope in a follow-up edit.
4. **Convert `gateway-frontend` in place** to a confidential client. Same client id, so the existing `roles` mapper and `api-audience` scope stay. Secret goes in user secrets, not in git or `realm-export.json`.
5. **Drop `UserMasters` entirely**, plus `UserMaster`, `UserInfo`, and the unused repository. Nothing else reads them.
6. **Named schemes now, admin later.** `User.Cookie` and `User.Oidc` only. A later admin login adds `Admin.Cookie` and `Admin.Oidc` (different cookie name, login path, and Keycloak client) without changing the user pipeline. The ticket table has a `Scheme` column so both can share it. When the second OIDC handler exists, set Duende `UseChallengeSchemeScopedTokens = true`.
7. **OIDC nonce and correlation cookies stay at the framework default** (`SameSite=None`, Secure). The session cookie is the only `SameSite=Strict` cookie. Keycloak is `http://localhost:8080` and the Gateway is `https://localhost:7006` (cross-scheme). `ResponseMode = query` keeps the callback a GET, outside the CSRF middleware.
8. **CSRF.** Any `POST`, `PUT`, `PATCH`, or `DELETE` under `/api` or `/bff` without header `X-CSRF: 1` gets **403**, whether or not the caller is signed in. GET `/bff/login`, GET `/bff/me`, and `/signin-oidc` are not checked.

## NuGet

Add to `Gateway/Gateway.csproj`:

- `Duende.AccessTokenManagement.OpenIdConnect` **4.3.0** (brings `Microsoft.AspNetCore.Authentication.OpenIdConnect` 8.0.32; the shared framework already exposes the OIDC APIs, this pins a compatible version)
- `AspNetCore.HealthChecks.NpgSql` **8.0.2**

Remove:

- `Microsoft.AspNetCore.Authentication.JwtBearer`

Add `<UserSecretsId>gateway-bff-local</UserSecretsId>` to the csproj.

## Keycloak (running realm and the export)

Update the `gateway-frontend` client in `Gateway/realm-export.json` and apply the same values in the Realm1 admin console (Clients → gateway-frontend). Do not recreate the container; that deletes `testuser`.

| Setting | Value |
| --- | --- |
| Client authentication | On (`publicClient: false`) |
| Standard flow | On |
| Implicit / direct access grants / service account | Off |
| PKCE | S256 (`pkce.code.challenge.method`) |
| Valid redirect URIs | `https://localhost:7006/signin-oidc` only |
| Valid post logout redirect URIs | `https://localhost:7006/signout-callback-oidc` |
| Web origins | empty (the confidential client does not run in the browser) |
| Use refresh tokens | On |
| Default scopes | keep `basic` (this is `sub`), `profile`, `email`, `roles`, `api-audience` |
| Protocol mapper `realm-roles` | keep claim name `roles` on the id token and the access token |

Credentials tab: copy the generated secret, then:

```powershell
dotnet user-secrets set "Authentication:OpenIdConnect:ClientSecret" "<secret>" --project .\Gateway\Gateway.csproj
```

Do not commit the secret. Leave `ClientSecret` as `""` in `appsettings.json`.

**Check:** open the client in the admin console and confirm the redirect URI, the confidential flag, and that Credentials shows a secret. `GET http://localhost:8080/realms/Realm1/.well-known/openid-configuration` still returns `issuer` `http://localhost:8080/realms/Realm1` and an `end_session_endpoint`.

## Configuration shape

Replace `Authentication:Jwt` in `Gateway/appsettings.json` with:

```json
"Authentication": {
  "OpenIdConnect": {
    "Authority": "http://localhost:8080/realms/Realm1",
    "ClientId": "gateway-frontend",
    "ClientSecret": "",
    "CallbackPath": "/signin-oidc",
    "SignedOutCallbackPath": "/signout-callback-oidc",
    "Scopes": [ "openid", "profile", "email" ]
  }
}
```

Remove the `Cors` section in the cleanup increment (after `gatewayui` is retired). Until then leave it unused so a half-finished branch does not advertise a dead origin.

`RequireHttpsMetadata` is false only when `IsDevelopment()`.

Logging: `builder.Logging.AddJsonConsole` with `IncludeScopes = true`.

## Auth pipeline

`Gateway/Auth/AuthSchemes.cs`

```csharp
public static class AuthSchemes
{
    public const string UserCookie = "User.Cookie";
    public const string UserOidc = "User.Oidc";
}
```

`Program.cs` registration:

- `DefaultScheme` = `User.Cookie`
- `DefaultChallengeScheme` = `User.Oidc` (Duende reads the OIDC client from this)
- `DefaultSignOutScheme` = `User.Cookie`
- Cookie name `__Host-rw.session`, `HttpOnly`, `SecurePolicy.Always`, `SameSite=Strict`, `Path=/`, no `Domain`
- `SessionStore` = `PostgresTicketStore`
- Sliding expiration 30 minutes (Keycloak SSO idle default). In `OnValidatePrincipal`, reject the ticket when `IssuedUtc` is older than 10 hours (Keycloak SSO max default) and return 401 via the cookie events.
- `OnRedirectToLogin` / `OnRedirectToAccessDenied`: if the path starts with `/api` or `/bff`, set 401 or 403 and do not redirect. Other paths may redirect to `/bff/login`.
- `OnSigningOut`: `RevokeRefreshTokenAsync()` then the normal sign-out, which removes the ticket.
- OIDC: `ResponseType=code`, `ResponseMode=query`, `UsePkce=true`, `SaveTokens=true`, `GetClaimsFromUserInfoEndpoint=true`, `MapInboundClaims=false`, `ClientSecret` from configuration, scopes from configuration.
- `TokenValidationParameters`: `NameClaimType=preferred_username`, `RoleClaimType=roles`.
- `AddOpenIdConnectAccessTokenManagement()` with no custom store. Tokens stay inside the ticket that `ITicketStore` persists.
- Authorization policy `RequireAuth`: authentication scheme `User.Cookie` only, `RequireAuthenticatedUser()`. YARP keeps `AuthorizationPolicy: RequireAuth`.

## Files

### Add

- `Gateway/Auth/AuthSchemes.cs`
- `Gateway/Auth/AuthTicket.cs` — `Key` (string PK), `Scheme` (string), `Value` (bytea), `ExpiresUtc` (timestamptz). Index on `ExpiresUtc`.
- `Gateway/Auth/PostgresTicketStore.cs` — `ITicketStore`. Protect and unprotect with data protection. On retrieve, delete the row when `ExpiresUtc` has passed and return null. Ignore rows for a different scheme only if the key collides (keys are unique).
- `Gateway/Auth/BffMeResponse.cs` — `userId`, `username`, `name`, `email`, `entitlements` (`string[]`).
- `Gateway/Endpoints/BffEndpoints.cs` — `MapBff()` extension.
- `Gateway/Middlewares/CorrelationIdMiddleware.cs`
- `Gateway/Middlewares/CsrfHeaderMiddleware.cs`
- `Gateway/Yarp/UserAccessTokenTransformProvider.cs` — `ITransformProvider` limited to routes whose `AuthorizationPolicy` is `RequireAuth`.
- EF migration `ReplaceUserMastersWithAuthTickets` (drop `UserMasters`, create `AuthTickets`).

### Change

- `Gateway/Program.cs` — pipeline below.
- `Gateway/GatewayDbContext.cs` — `DbSet<AuthTicket> AuthTickets` only.
- `Gateway/Gateway.csproj` — packages and user secrets id.
- `Gateway/appsettings.json` — OIDC section, JSON console is code not config.
- `Gateway/realm-export.json` — client conversion.
- `docs/dev-setup.md` — after verification, replace the `gatewayui` steps.

### Remove (cleanup increment, after the login check passes)

- `Gateway/DAO/UserMaster.cs`
- `Gateway/DTO/UserInfo.cs`
- `Gateway/Repository/IRepository.cs`
- `Gateway/Repository/Repository.cs`
- `gatewayui/` source (the Vite app, not a solution project). Leave `rupeewise.client` alone.
- CORS policy and `Cors` config.
- `AddScoped<IRepository, Repository>()`.

`WeatherForecastController` stays. `[Authorize(Roles = "user")]` now runs against the cookie principal. It is the local smoke endpoint that does not need `RupeeWise.Server`.

## Pipeline order

```
UseHttpsRedirection
CorrelationIdMiddleware
CsrfHeaderMiddleware
UseAuthentication
UseAuthorization
MapHealthChecks /health and /ready
MapBff
MapReverseProxy
MapControllers
```

No CORS middleware after `gatewayui` is removed.

## Endpoints

`GET /bff/login`

- Anonymous.
- `Challenge(User.Oidc)` with `AuthenticationProperties.RedirectUri` set to a local `returnUrl` or `/`.
- Reject protocol-relative and absolute return URLs.

`GET /signin-oidc`

- OIDC handler. Exchanges the code with the confidential client, validates the id token, saves tokens into the ticket, stores the ticket, sets `__Host-rw.session`.

`GET /bff/me`

- `RequireAuthorization("RequireAuth")`.
- 401 when the cookie is missing or the ticket is gone.
- JSON: `userId` = `sub`, `username` = `preferred_username`, `name` = `name`, `email` = `email`, `entitlements` = `[]`.

`POST /bff/logout`

- Requires `X-CSRF: 1` and a session.
- Cookie `OnSigningOut` revokes the refresh token.
- `SignOut(User.Cookie)` deletes the ticket and expires the cookie.
- `SignOut(User.Oidc)` redirects the browser to Keycloak `end_session_endpoint` with `id_token_hint`, then back to `/signout-callback-oidc`.

## YARP transform

`UserAccessTokenTransformProvider` on `RequireAuth` routes only:

1. Remove the `Cookie` header from the proxy request.
2. `await httpContext.GetUserAccessTokenAsync()`. On `!Succeeded` or an empty access token, set **401** and skip the proxy (`context.HttpContext.SetEndpoint(null)` is not sufficient). Use the YARP pattern of a proxy pipeline middleware registered in `MapReverseProxy` that returns before `next()` when the token is missing, plus the transform that sets `Authorization: Bearer` and strips `Cookie`.
3. Do not log the token. Log the correlation id and the upstream path.
4. Forward `X-Correlation-ID` to `RupeeWise.Server`.

Existing path rewrite and destination stay as they are. No Vite dev-server route in this phase (NFR-07).

## Session table

`PostgresTicketStore` methods:

- `StoreAsync` — insert protected bytes and expiry from `ticket.Properties.ExpiresUtc` (fallback: 30 minutes).
- `RenewAsync` — replace value and expiry.
- `RetrieveAsync` — unprotect, or delete and return null if expired or protection fails.
- `RemoveAsync` — delete by key.

Apply with:

```powershell
dotnet ef database update --project .\Gateway\Gateway.csproj
```

## Observability

- `CorrelationIdMiddleware` reads `X-Correlation-ID` when it matches `^[A-Za-z0-9\-_.]{1,64}$`; otherwise generates a GUID. Sets `HttpContext.TraceIdentifier`, the response header, and a logging scope `CorrelationId`.
- JSON console logging includes that scope.
- `AddHealthChecks().AddNpgSql(connectionString, name: "gatewaydb", tags: ["ready"])`.
- `GET /health` — liveness, predicate matches nothing, anonymous.
- `GET /ready` — runs the `ready` tag. 503 when Postgres is down.

## Increments

Each increment is one compile-and-check slice. Do not start the next until its check passes.

### 1. Keycloak client and secrets

Export file plus the admin-console steps above. User-secrets id in the csproj. No Gateway behavior change yet.

**Check:** admin console shows a confidential `gateway-frontend`, redirect `https://localhost:7006/signin-oidc`, and a secret stored only in user secrets (`dotnet user-secrets list --project .\Gateway\Gateway.csproj` shows the key, not a committed value).

### 2. Cookie, OIDC, ticket store, login, `/bff/me`

Packages, `AuthTicket`, migration, store, scheme registration, `GET /bff/login`, `GET /bff/me`. Remove JwtBearer as the incoming scheme in this increment so there is one auth pipeline. Keep YARP `RequireAuth` pointed at the cookie policy in the same edit, or proxied calls 401 until increment 4. That is expected.

**Check:**

1. `dotnet ef database update` creates `AuthTickets` and drops `UserMasters`.
2. Browser: `https://localhost:7006/bff/login` → Realm1 login as `testuser` (role `user`) → land on `/`.
3. DevTools: cookie name `__Host-rw.session`, HttpOnly, Secure, SameSite Strict. No access token, refresh token, or id token in any cookie or in `localStorage` / `sessionStorage`.
4. `GET https://localhost:7006/bff/me` returns 200 with `userId`, `username`, `name`, `email`, `entitlements: []`.
5. A private window `GET /bff/me` returns 401, not a redirect to Keycloak.
6. Gateway log contains `refreshTokenPresent=true` and no token value.
7. `GET /WeatherForecast` with the session returns 200. Without the session it returns 401.

### 3. Logout

`POST /bff/logout` and federated sign-out. CSRF is not in place yet, so this check can omit the header; increment 4 adds the rejection.

**Check:** from the Gateway origin (a short-lived Development page is not required if curl can send the cookie):

```powershell
curl.exe -k -c C:\Users\karti\AppData\Local\Temp\rw.cookies -b C:\Users\karti\AppData\Local\Temp\rw.cookies -X POST https://localhost:7006/bff/logout -D -
```

Use the cookie captured from the browser session. Expect a redirect to Keycloak's end-session endpoint, then `/signout-callback-oidc`. After that, `GET /bff/me` with the same cookie jar is 401, the `AuthTickets` row is gone, and a new `/bff/login` prompts for Keycloak credentials again (SSO session ended).

### 4. CSRF

`CsrfHeaderMiddleware`.

**Check:**

- `POST /bff/logout` without `X-CSRF: 1` → 403, session still valid (`GET /bff/me` still 200).
- `POST /bff/logout` with `X-CSRF: 1` → federated logout from increment 3.
- `DELETE https://localhost:7006/api/rupeewise/anything` without the header → 403, and the expense API is not called.
- `GET /bff/me` and `GET /bff/login` still work without the header.

### 5. YARP bearer transform

`UserAccessTokenTransformProvider` and the proxy-pipeline 401 short-circuit.

**Check:** with a session cookie and no `Authorization` header:

```powershell
curl.exe -k -b C:\Users\karti\AppData\Local\Temp\rw.cookies https://localhost:7006/api/rupeewise/Expense/GetPaymentMethods
```

Expect 200 and `{ "Card": 1, "Bank": 2, "Cash": 3 }` while `RupeeWise.Server` is on `https://localhost:7105`. Repeat the call twice in parallel after the access token is near expiry (or temporarily set Keycloak access-token lifespan to 60 seconds) and confirm both succeed and the ticket row was updated once. No `Cookie` header on the outbound proxy request (confirm with a debug log of outbound header names only). Missing or expired session → 401, no proxy call.

### 6. Health and correlation

**Check:**

- `GET /health` → 200 with no cookie.
- Stop Postgres (or use a bad connection string in a one-off run) → `GET /ready` is 503; `GET /health` stays 200. Restore Postgres → `/ready` is 200.
- A request with `X-Correlation-ID: phase1-check` echoes that value and the JSON log line includes `CorrelationId=phase1-check`.
- A request with a header containing spaces gets a generated id instead of the supplied value.

### 7. Cleanup

Drop the user-master types (already dropped from the database in increment 2), remove CORS, delete `gatewayui` source, update `docs/dev-setup.md` so the documented path is `/bff/login`, `/bff/me`, and the proxied payment-methods call. Remove the public client's redirect to port 3500 from the doc.

**Check:** solution builds. `rg UserMasters` and `rg gateway-frontend` in the repo find only the confidential client id and the realm export. `https://localhost:7006/bff/login` still completes.

## Out of scope

- React shell and Vite proxy (NFR-07).
- Entitlement checks (Phase 3). `/bff/me` returns an empty array.
- Admin login page, admin client, and `Admin.*` schemes. Only the seam above is added.
- Changing `RupeeWise.Server` to validate the bearer token.
- Moving the existing Postgres password out of `appsettings.json`.

## Risks

- **Cross-scheme cookies.** If the OIDC correlation cookie is forced to `SameSite=Strict`, login fails on the callback with a correlation error. Leave those cookies on the framework default.
- **`__Host-rw.session` requires a secure cookie.** The `http` launch profile on port 5064 cannot complete login. Verification uses the `https` profile only.
- **Duende challenge scheme.** If `DefaultChallengeScheme` is switched to the cookie to "stop redirects", token refresh breaks. Keep the split described above.
- **Keycloak refresh rotation.** Realm token settings that revoke a refresh token on use are safe only because Duende serializes refresh per session. Do not add a second refresher.
- **Live realm drift.** Editing `realm-export.json` does not change the running container. The admin-console checklist is required on this machine.
- **Logout without `id_token`.** `SaveTokens` must stay true or the end-session redirect has no `id_token_hint` and Keycloak will not end the SSO session.
- **Ticket protection key.** Data-protection keys live in the local user profile. A second machine or a new user profile cannot unprotect existing tickets; users sign in again. Acceptable for local development.
