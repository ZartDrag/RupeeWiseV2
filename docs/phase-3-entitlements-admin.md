# Phase 3 — Product entitlements and a separate admin portal

Status: implemented.

The approved plan is below. BRD v1.2 FR-20 and FR-21 add three details that this implementation includes: audit rows store previous state, new state, and an optional reason; products and users can be enabled and disabled; the audit list accepts a search string.

## Context

Phase 1 and Phase 2 are in place. The Gateway at `https://localhost:7006` is the BFF. The browser holds `__Host-rw.session`. Tokens live in `GatewayDb.AuthTickets`. YARP route `rupeewise-service-route` uses policy `RequireAuth`, rewrites `/api/rupeewise/{**catch-all}` to `/api/{**catch-all}`, and forwards a bearer token to `https://localhost:7105`. `GET /bff/me` returns `entitlements: []` from `Gateway/Endpoints/BffEndpoints.cs`. `RupeeWise.Server` accepts any valid Realm1 token with audience `gateway-api` and isolates rows by `sub`.

This phase turns product access into default-deny, enforced twice: at the Gateway edge and again inside RupeeWise. A platform admin manages users, products, entitlements, and the audit log from a page on the Gateway at `/admin`. That page is a separate login from the end-user session. The React app on port 5173 stays unwired. Nothing is committed unless asked. The Postgres password stays in `appsettings.json`. Client secrets stay in user-secrets `gateway-bff-local`.

The Word BRD at `docs/Multi-Product_Platform_RupeeWise_BRD_v1.2.docx` could not be unpacked while plan mode blocked shell. The first implementation action is to extract that file. If it requires a behavior this plan does not cover, stop and revise the plan before editing code.

## Decisions

1. **Two stores, one rule.** `GatewayDb` is the catalog and the audit record. Keycloak client roles are what the access token carries. Grant and revoke write both, then refresh active user sessions. `RupeeWise.Server` reads only the token. It never opens `GatewayDb` and never gains a foreign key to it.
2. **Active entitlement means a product code.** `/bff/me` keeps `string[] entitlements`. The values are product codes with `RevokedAt == null`, loaded from `GatewayDb`. A grant or revoke shows up on the next `/bff/me` of the existing session.
3. **Product access is the client roles `user` and `admin` on Keycloak client `rupeewise`.** A protocol mapper on `gateway-frontend` copies those roles into the multivalued access-token claim `rupeewise_roles`. The edge policy and the server policy allow the request when that claim contains `user` or `admin`. Realm role `user` stays the WeatherForecast sample role. The existing unused realm role `admin` stays unused.
4. **Platform admin is a separate role.** Keycloak client `gateway-admin` has client role `platform-admin`. The name lives in configuration `PlatformAdmin:Role`. The portal and the admin APIs depend on policy `RequirePlatformAdmin`. A platform admin has no product access until a product entitlement is granted.
5. **Admin login is a second BFF session.** Schemes `Admin.Cookie` and `Admin.Oidc`, cookie `__Host-rw.admin` (HttpOnly, Secure, SameSite=Strict, Path=/). Redirect URI `https://localhost:7006/admin/signin-oidc`. After Keycloak, the browser lands on `/admin/signed-in` for 400ms and then `/admin`, the same Strict-cookie continue page Phase 1 uses. User defaults stay `User.Cookie` and `User.Oidc`. Duende gets `UseChallengeSchemeScopedTokens = true`, and the product proxy asks for the `User.Oidc` token.
6. **Default deny.** A signed-in user with no active `rupeewise` entitlement receives 403 on `/api/rupeewise/**`. A missing session stays 401. Existing users are not backfilled.
7. **Audit rows are insert-only.** The entitlement row also stores `GrantedAt`, `GrantedBy`, `RevokedAt`, and `RevokedBy`. A Postgres trigger rejects `UPDATE` and `DELETE` on `AuditLog`. The application only inserts.
8. **One active entitlement per user and product.** Partial unique index on `(UserId, ProductId)` where `RevokedAt` is null. Changing `user` to `admin` revokes the active row and inserts a new one. Repeating the same grant is a no-op.
9. **Keycloak changes go to the running Realm1 and to `Gateway/realm-export.json`.** The container is not recreated. New client secrets are written with `dotnet user-secrets` and left blank in `appsettings.json`.
10. **The directory is hidden behind `IIdentityDirectory`.** User list, user create, role assign, and role remove go through that interface. The current implementation calls the Realm1 Admin API with a service account, client `gateway-provisioner`. The page never sees a Keycloak URL or a token.

## Data model (`GatewayDb` only)

`Products`

| Column | Notes |
| --- | --- |
| `Id` | uuid primary key |
| `Code` | unique, `rupeewise` for the seed |
| `Name` | `RupeeWise` |
| `KeycloakClientId` | `rupeewise` |
| `IsActive` | bool |
| `CreatedAt` | timestamptz |

`UserProductEntitlements`

| Column | Notes |
| --- | --- |
| `Id` | uuid primary key |
| `UserId` | Keycloak `sub`. No FK to a user table |
| `ProductId` | FK to `Products` inside `GatewayDb` |
| `Role` | `user` or `admin` |
| `GrantedAt`, `GrantedBy` | timestamptz, uuid |
| `RevokedAt`, `RevokedBy` | null while active |

`AuditLog`

| Column | Notes |
| --- | --- |
| `Id` | bigint identity |
| `OccurredAt` | timestamptz |
| `ActorUserId` | uuid |
| `Action` | `UserCreated`, `ProductCreated`, `Grant`, `Revoke`, `PlatformAdminGranted`, `PlatformAdminRevoked` |
| `TargetUserId` | uuid, null when the action has no target user |
| `ProductCode` | text, null when the action has no product |
| `Detail` | text. Username or role. Passwords and tokens are never stored |

`AuthTickets` gains nullable `UserId` (uuid, indexed) so a grant can find that user's sessions. Store and renew copy `sub` onto the row. Existing rows stay null until the next renew; the refresher still opens those tickets.

Seed, in the migration: product id `8f4e2c10-6b3a-4d59-9c71-2a6e0f5b8d34`, code `rupeewise`, name `RupeeWise`, Keycloak client `rupeewise`, active. `RupeeWiseDb` is not migrated.

## Keycloak

Apply all of this to the running realm and the export.

| Client | Settings |
| --- | --- |
| `rupeewise` | Bearer-only resource client. Client roles `user` and `admin`. No secret in the browser. |
| `gateway-admin` | Confidential. Standard flow on. PKCE S256. Redirect `https://localhost:7006/admin/signin-oidc`. Post-logout `https://localhost:7006/admin/signout-callback-oidc`. Refresh tokens on. Client role `platform-admin`. Mapper puts that role on the access token and the id token as claim `roles`. |
| `gateway-provisioner` | Service account only. Standard flow off. Service-account roles from `realm-management`: `manage-users`, `view-users`, `query-users`, `manage-clients`, `view-clients`. |
| `gateway-frontend` | Unchanged login settings. Add mapper `rupeewise-roles`: client roles of client `rupeewise`, claim `rupeewise_roles`, multivalued, access token and id token. |

Secrets:

```powershell
dotnet user-secrets set "Authentication:AdminOpenIdConnect:ClientSecret" "<secret>" --project .\Gateway\Gateway.csproj
dotnet user-secrets set "Keycloak:Provisioner:ClientSecret" "<secret>" --project .\Gateway\Gateway.csproj
```

Config added to `Gateway/appsettings.json` with empty secrets:

```json
"Authentication": {
  "AdminOpenIdConnect": {
    "Authority": "http://localhost:8080/realms/Realm1",
    "ClientId": "gateway-admin",
    "ClientSecret": "",
    "CallbackPath": "/admin/signin-oidc",
    "SignedOutCallbackPath": "/admin/signout-callback-oidc"
  }
},
"Keycloak": {
  "Provisioner": {
    "TokenEndpoint": "http://localhost:8080/realms/Realm1/protocol/openid-connect/token",
    "AdminBaseUrl": "http://localhost:8080/admin/realms/Realm1",
    "ClientId": "gateway-provisioner",
    "ClientSecret": ""
  }
},
"PlatformAdmin": { "Role": "platform-admin" }
```

Check, without printing secrets: both clients exist, `rupeewise` has roles `user` and `admin`, `gateway-admin` has `platform-admin`, and `gateway-frontend` has the `rupeewise_roles` mapper. `dotnet user-secrets list` shows the key names.

## Enforcement

`RequiresRupeeWise` authenticates only `User.Cookie`, requires an authenticated user, then runs `RupeeWiseEntitlementHandler`:

1. Load the user access token. Failure ends as 401.
2. Read `rupeewise_roles` from that token.
3. Read the active `rupeewise` role from `UserProductEntitlements`.
4. When the token and the row disagree, call Duende once with `ForceRenewal` (confirm the property name on package 4.3.0; a direct refresh-token POST is the fallback) and read the token again.
5. Allow when the token contains `user` or `admin`. Otherwise the existing `StatusCodeAuthorizationResultHandler` returns 403.

`Gateway/appsettings.json` route `rupeewise-service-route` switches `AuthorizationPolicy` to `RequiresRupeeWise`. `UserAccessTokenTransformProvider` and `UserAccessTokenProxy` attach the bearer for that policy as they do today for `RequireAuth`. The forwarded token is the one the handler just renewed, so RupeeWise sees the same roles.

`RupeeWise.Server` adds policy `RequireRupeeWise`: authenticated, plus claim `rupeewise_roles` containing `user` or `admin`. Every product controller uses that policy. Swagger stays anonymous. A missing or malformed bearer stays 401. A valid token without the claim is 403.

Grant and revoke, in `EntitlementService`:

1. Change the Keycloak client role through `IIdentityDirectory`.
2. In one `GatewayDb` transaction, insert or revoke the entitlement row and insert the audit row.
3. If the database write fails after Keycloak changed, put the Keycloak role back and return an error. The audit row is not written.
4. Refresh every active `User.Cookie` ticket for that `UserId` with the `gateway-frontend` refresh token. Replace `access_token`, `expires_at`, and `refresh_token` when Keycloak rotates it. Do not log token values.
5. The handler's one forced renewal covers a session the proactive pass missed.

Same-role grant does nothing and writes no audit row.

## Admin surface

Browser page: `Gateway/wwwroot/admin/index.html` plus `admin.css` and `admin.js`. `GET /admin` redirects an anonymous browser to `/admin/login`. The user cookie is not read here.

APIs, policy `RequirePlatformAdmin`, scheme `Admin.Cookie`. They sit under `/api/admin`, so `CsrfHeaderMiddleware` already requires `X-CSRF: 1` on POST, PUT, PATCH, and DELETE.

| Method and path | Behavior |
| --- | --- |
| `GET /api/admin/users?search=` | Keycloak user search |
| `POST /api/admin/users` | Create the user, set a non-temporary password, write `UserCreated`. The password is not stored or logged |
| `POST /api/admin/users/{id}/platform-admin` | Body `{ "enabled": true \| false }`. Assign or remove client role `platform-admin`. Audit the change |
| `GET /api/admin/products` | Catalog |
| `POST /api/admin/products` | Insert the product, create the Keycloak client with roles `user` and `admin`, audit `ProductCreated`. The new code does not gain a YARP route in this phase. Only `rupeewise` is proxied |
| `POST /api/admin/entitlements/grant` | `{ userId, productCode, role }` |
| `POST /api/admin/entitlements/revoke` | `{ userId, productCode }` |
| `GET /api/admin/audit?take=` | Newest rows. No update or delete route |

The page has four areas: users, products, entitlements, audit. It sends `X-CSRF: 1` and the admin cookie. `rupeewise.client` is not modified.

## Files

### Add

- `Gateway/Entitlements/Product.cs`
- `Gateway/Entitlements/UserProductEntitlement.cs`
- `Gateway/Entitlements/AuditEntry.cs`
- `Gateway/Entitlements/IIdentityDirectory.cs`
- `Gateway/Entitlements/KeycloakIdentityDirectory.cs`
- `Gateway/Entitlements/IEntitlementService.cs`
- `Gateway/Entitlements/EntitlementService.cs`
- `Gateway/Entitlements/SessionTokenRefresher.cs`
- `Gateway/Auth/RupeeWiseEntitlementHandler.cs`
- `Gateway/Auth/ProductRoleClaim.cs` — reads `rupeewise_roles` from a JWT payload or a principal
- `Gateway/Endpoints/AdminEndpoints.cs`
- `Gateway/wwwroot/admin/index.html`, `admin.css`, `admin.js`
- EF migration `AddProductEntitlements` on `GatewayDbContext`
- `RupeeWise.Server/Auth/RupeeWiseAccess.cs` — the same claim check, local to the server

### Change

- `Gateway/GatewayDbContext.cs` — three `DbSet`s and the `AuthTicket.UserId` index
- `Gateway/Auth/AuthTicket.cs` — `UserId`
- `Gateway/Auth/AuthSchemes.cs` — `AdminCookie`, `AdminOidc`
- `Gateway/Auth/PostgresTicketStore.cs` — persist `UserId`
- `Gateway/Auth/CookieTicketStoreConfigurator.cs` — session store for `Admin.Cookie` as well
- `Gateway/Auth/LocalReturnUrl.cs` — admin continue URL `/admin/signed-in`
- `Gateway/Program.cs` — admin OIDC, both policies, Duende scoped tokens, static files, `MapAdmin`
- `Gateway/Endpoints/BffEndpoints.cs` — `/bff/me` loads active product codes
- `Gateway/Yarp/UserAccessTokenTransformProvider.cs` and `UserAccessTokenProxy.cs` — policy `RequiresRupeeWise`
- `Gateway/appsettings.json` — sections above and the route policy
- `Gateway/realm-export.json`
- `RupeeWise.Server/Program.cs` — policy `RequireRupeeWise`
- Product controllers — `[Authorize(Policy = "RequireRupeeWise")]`
- `RupeeWise.Server.Tests/Support/TestAuthHandler.cs` — emit `rupeewise_roles=user` unless the request asks for none
- `docs/dev-setup.md` — admin login, the platform-admin role, and default deny

### Leave in place

- `rupeewise.client` Vite proxy to port 7105
- `RupeeWiseDb` schema
- WeatherForecast realm role `user`
- Cookie `__Host-rw.session` and the user OIDC client id

## Increments

### 1. Data model

Entities, `GatewayDbContext`, migration, seed, audit trigger, `AuthTickets.UserId`. Apply the migration to `GatewayDb`.

Check: `\d` shows `Products`, `UserProductEntitlements`, and `AuditLog`. The seed row `rupeewise` is present. `AuthTickets` still has its rows. `RupeeWiseDb` is unchanged. An `UPDATE` on `AuditLog` fails. `GET /api/rupeewise/Expense/GetPaymentMethods` for a signed-in user still behaves as it does today, because the policy has not changed yet.

### 2. Keycloak roles

Export plus the live realm. User-secrets for the two new clients. No Gateway behavior change.

Check: admin API lists the three clients and the roles. A token minted after assigning `rupeewise` / `user` contains `rupeewise_roles`. A token without that assignment does not. `platform-admin` is absent from a `gateway-frontend` token.

### 3. Directory, entitlement service, session refresh

`IIdentityDirectory`, `EntitlementService`, `SessionTokenRefresher`. No HTTP surface yet. Grant and revoke can be called from a focused test or a one-off local call that is removed before the next increment.

Check: granting writes the entitlement, the audit row, and the Keycloak role, and replaces the access token on that user's ticket. Revoking clears the role, sets `RevokedAt`, and appends a second audit row. A repeated grant writes nothing new.

### 4. Admin login

Schemes, cookie, `/admin/login`, `/admin/signed-in`, `/admin`. Assign `platform-admin` to one admin user in the live realm.

Check: `/admin/login` reaches the Realm1 form and returns to `/admin`. The admin cookie is `__Host-rw.admin` and is invisible to page script. The user cookie is unchanged in a second browser profile. A signed-in user without `platform-admin` receives 403 on `/admin`.

### 5. Admin APIs and page

Endpoints and the static page.

Check: from `/admin`, create a user, create a product, grant `rupeewise` as `user`, revoke it, and read the audit list. `POST` without `X-CSRF: 1` returns 403 and adds no audit row. The password does not appear in logs or in `Detail`.

### 6. Edge policy and `/bff/me`

`RequiresRupeeWise`, YARP policy swap, `/bff/me` reads the database, handler force-renews when the token and the row disagree.

Check: a signed-in user with no entitlement gets `/bff/me` with `[]` and 403 on payment methods. After a grant, the same browser, without visiting `/bff/login`, gets `["rupeewise"]` and payment methods 200. After a revoke, the same browser gets `[]` and 403.

### 7. Server policy and tests

`RequireRupeeWise` on the product controllers. Test auth adds the claim so the current suite stays green. One new test covers the missing claim.

Check: `dotnet test RupeeWise.Server.Tests\RupeeWise.Server.Tests.csproj --nologo` passes. The new test is 403. Missing and malformed bearers stay 401. Swagger stays 200.

### 8. Docs

Update `docs/dev-setup.md` with the admin URL, how to assign `platform-admin`, and the fact that product calls return 403 until an entitlement exists. Add `docs/phase-3-entitlements-admin.md` only if asked, matching how Phase 1 and Phase 2 plans were saved.

## Verification

Run the live checks against Keycloak, `GatewayDb`, the Gateway, and `RupeeWise.Server`. Use two browser contexts. Do not print tokens, secrets, or passwords.

1. **Default deny.** Sign in through `/bff/login` as a user with no entitlement. `GET /bff/me` is 200 and `entitlements` is `[]`. `GET /api/rupeewise/Expense/GetPaymentMethods` with that cookie is 403. Anonymous `/bff/me` stays 401.
2. **Grant.** In the other context, sign in at `/admin/login` as the platform admin. Grant `rupeewise` role `user`. The page shows the active entitlement. `AuditLog` has a `Grant` row. Keycloak shows client role `rupeewise` / `user` on that user.
3. **Mid-session visibility.** Back in the first context, do not open `/bff/login`. `GET /bff/me` includes `rupeewise`. Payment methods returns 200 and the payment-method map.
4. **Revoke.** The admin revokes. The first context, still without a new login, gets `entitlements: []` and payment methods 403. The entitlement row has `RevokedAt`. The Keycloak role is gone. `AuditLog` has a `Revoke` row and the `Grant` row is still there.
5. **Audit immutability.** `UPDATE` and `DELETE` on `AuditLog` fail. The admin page has no edit or delete control for those rows.
6. **Separation.** The user cookie gets 401 or 403 from `GET /api/admin/products`. The platform admin, with no product entitlement, gets 403 from payment methods. `POST /api/admin/entitlements/grant` without `X-CSRF: 1` is 403 and writes no row.
7. **Server suite.** The command in increment 7 passes, including the new 403 test.

## Risks

- **Live realm drift.** Saving `realm-export.json` does not change the container. Increment 2 applies the same clients to Realm1. Recreating the container would drop users, so this phase does not do that.
- **Two OIDC clients in one Duende registration.** `UseChallengeSchemeScopedTokens` has to be set, and the product proxy has to request `User.Oidc`. A mix-up would refresh the user token with the admin client and the proxy would start failing.
- **Strict admin cookie.** The Keycloak redirect will not send `__Host-rw.admin`. `/admin/signed-in` with the 400ms continue is required. A direct land on `/admin` from the callback would look like a failed login.
- **Token and database disagree.** The handler's single forced renewal is what makes revoke take effect inside the access-token lifetime (300 seconds in the realm). If that renewal fails, the API can stay 403 or 200 until the ticket is refreshed. The grant path tries every matching ticket first and logs a warning with the user id and no token.
- **Keycloak succeeds and the database fails.** The service puts the Keycloak role back before returning the error. A compensation failure is logged with the user id and product code so it can be repaired by a later revoke or grant.
- **Service-account scope.** `gateway-provisioner` can manage users and clients. The secret stays in user-secrets. Logs and audit details omit tokens and passwords.
- **Existing tests.** Adding the server policy without the test claim would turn the current suite into 403s. The claim is added in the same increment as the policy.
- **Default deny locks out current product users.** `testuser` and anyone else need an explicit grant after this phase. There is no migration that grants them.
- **New products have catalog rows and Keycloak roles, and no proxy route.** Only the seeded `rupeewise` route enforces `RequiresRupeeWise`.
- **Ticket scan.** `UserId` on `AuthTickets` keeps the refresh off a full-table unprotect after the first renew. Null rows from Phase 1 are opened once.
- **Gateway static files.** `UseStaticFiles` must run so `/admin` assets load. The user pipeline's 401-on-redirect behavior stays on `User.Cookie`. `Admin.Cookie` redirects HTML navigations to `/admin/login` and returns 401 for `/api/admin`.
