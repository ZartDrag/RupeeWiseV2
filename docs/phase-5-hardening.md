# Phase 5 — Hardening, observability, and production readiness

Status: implemented. On 2026-12-20, Gateway.Tests (17) and RupeeWise.Server.Tests (21) passed. A live sign-in at `https://localhost:7006` showed Access Required, both host cookies as HttpOnly, Secure, SameSite Strict, and Path `/`, no token in `document.cookie`, `localStorage`, or `sessionStorage`, and `/bff/me` limited to userId, username, name, email, and entitlements. Thirty parallel payment-method calls returned 403 and no 500. Postgres and Keycloak were left running. Do not commit unless asked.

Phases 1–4 stay as they are. The Gateway at `https://localhost:7006` is the BFF. The browser holds `__Host-rw.session` or `__Host-rw.admin`. Tokens stay in `GatewayDb.AuthTickets`. YARP forwards `/api/rupeewise/**` to `https://localhost:7105` with a bearer token. Product access is default-deny at the Gateway (`RequiresRupeeWise`) and again on `RupeeWise.Server` (`rupeewise_roles`). `/admin` stays a separate login. Realm1 access tokens already live for 300 seconds (`accessTokenLifespan` in `Gateway/realm-export.json`) and refresh tokens cannot be reused (`refreshTokenMaxReuse`: 0).

Nothing in this phase weakens CSRF, cookie flags, the separate admin page, or default-deny. No Gateway CORS policy. No JwtBearer scheme on the Gateway. No foreign key from `RupeeWiseDb` to `GatewayDb`. No new product. No Keycloak container recreate. No Redis. No database migration. The local Postgres password already committed in `appsettings.json` is not copied into new files and is not rewritten in git history.

## What is already in place

- Gateway `CorrelationIdMiddleware` accepts a safe `X-Correlation-ID` or generates one, stores it on `HttpContext.Items`, echoes it, and forwards it on the YARP request. It does not forward W3C `traceparent`.
- Gateway logs are Microsoft `JsonConsole`. The server logs are Serilog text lines to the console and `Logs/log-*.txt`. The server pushes `UserId` after authentication. The Gateway pushes `AdminId` only inside `/api/admin`.
- Gateway `GET /health` is anonymous and checks nothing. `GET /ready` checks `GatewayDb`. The server has no health endpoints.
- Admin grant, revoke, and related actions already insert an append-only `AuditLog` row and log `Admin action {Action}`.
- `xmin` row versions and `Concurrent_deposits_keep_the_committed_balance_and_return_conflict` already exist on the server.
- Duende Access Token Management 4.3.0 refreshes the user token for the proxy. `SessionTokenRefresher` is a second path used after entitlement changes. It posts the refresh token itself and does not take a per-user lock. A parallel refresh can burn the single-use Keycloak refresh token.
- There is no rate limiter, no OpenTelemetry meter, and no `appsettings.Staging.json` or `appsettings.Production.json`.

## Decisions

1. **One JSON log shape on stdout.** Both hosts use Serilog.AspNetCore with the compact JSON formatter. Each event includes `Service`, `CorrelationId`, `TraceId`, `SpanId`, and when known `UserId` or `AdminId`. Development also keeps a rolling JSON file under that project's `Logs/` so a local run is readable without a collector. Production and staging write stdout only. Query strings are not logged: OIDC callbacks carry `code` and `state`. Paths are logged. Headers are not dumped.
2. **Redact secrets in the logger.** A Serilog destructuring policy replaces property values whose names contain `token`, `secret`, `password`, `cookie`, or `authorization` (any case) with `[redacted]`. Log statements are reviewed so access tokens, refresh tokens, client secrets, and the Postgres password are not message text. The existing “client secret is empty” warning stays; it does not print the secret. Bearer presence stays a boolean.
3. **W3C trace context plus the existing correlation id.** ASP.NET Core activities stay in W3C format. The Gateway forwards `traceparent`, `tracestate`, and `X-Correlation-ID` on the product proxy. The server reads all three, continues the incoming trace, and echoes the correlation id. Export is optional. The app runs with no collector.
4. **OpenTelemetry, no required backend.** Meters and traces are recorded in-process with the OpenTelemetry SDK for .NET 8. If `OTEL_EXPORTER_OTLP_ENDPOINT` is set, traces and metrics export OTLP. If `Observability:Prometheus:Enabled` is true, `GET /metrics` is mapped. Development turns Prometheus on. Staging and production leave it off until an operator enables it. `/metrics` is anonymous, GET-only, and omitted from the shell. It is not a user feature. Production exposure is a network decision, documented in the runbook, because a scraper cannot send the session cookie.
5. **Built-in rate limiter.** `System.Threading.RateLimiting` via `Microsoft.AspNetCore.RateLimiting`. No extra package. Fixed windows, configured under `RateLimiting`. A limited call returns 429, `Retry-After`, and `{ "error": "Too many requests.", "status": 429 }`. CSRF still runs first, so a missing `X-CSRF` stays 403. The partition is the authenticated `sub` when present, otherwise the remote IP. `X-Forwarded-For` is not trusted unless `RateLimiting:TrustForwardedHeaders` is true (default false). The Gateway is the edge today, so the socket address is the client.
6. **What is limited.** There is no public registration route; Realm1 self-registration stays off. `POST /api/admin/users` is covered by the admin limit.

   | Policy | Routes | Limit | Window |
   | --- | --- | --- | --- |
   | Auth | `GET /bff/login`, `GET /admin/login` | 10 | 60s, per IP |
   | Logout | `POST /bff/logout`, `POST /api/admin/logout` | 30 | 60s |
   | Admin | `/api/admin/**` and `GET /admin` | 60 | 60s, per admin id |
   | Product writes | `POST`, `PUT`, `PATCH`, `DELETE` on `/api/rupeewise/**` | 120 | 60s, per user id |

   OIDC callbacks (`/signin-oidc`, `/admin/signin-oidc`, `/bff/signed-in`, `/admin/signed-in`) are not limited. Health, ready, metrics, and static shell files are not limited. The same product-write policy is applied on `RupeeWise.Server` for direct callers to port 7105. The two processes keep separate counters, so a normal shell session is not double-charged. Reads are not limited.
7. **Refresh locking stays in-process.** During implementation, confirm how Duende 4.3 serializes user-token refresh. If it already locks per session, do not wrap `GetUserAccessTokenAsync` again. If it does not, add a lock in `UseUserAccessToken` keyed by the session id. Either way, one test must show two overlapping refreshes produce a single token-endpoint POST. `SessionTokenRefresher` gets its own per-user `SemaphoreSlim` regardless, because that path does not go through Duende and Keycloak refresh tokens are single-use. Different users do not block each other. A second Gateway instance is out of scope; the runbook says the lock is per process.
8. **Health stays split.** `/health` means the process is up and checks nothing. `/ready` means dependencies answer.

   | Host | `/ready` checks |
   | --- | --- |
   | Gateway | `GatewayDb`; Keycloak `/.well-known/openid-configuration` (HTTP 200, 2s timeout); `GET https://localhost:7105/health` |
   | RupeeWise.Server | `RupeeWiseDb` |

   Development accepts the ASP.NET dev certificate for the upstream health call, matching the shell forwarder. Other environments require a valid certificate. Keycloak down makes Gateway `/ready` 503 and leaves `/health` 200. Login and refresh fail in that state; existing access tokens still validate until they expire.
9. **Environment files, not a cloud vault.** `appsettings.json` keeps the current local connection strings and blank client secrets. New `appsettings.Staging.json` and `appsettings.Production.json` on both hosts leave connection strings and client secrets empty, set `RequireHttpsMetadata` true, disable Prometheus, and set log level Warning for Microsoft namespaces. Deployed values come from environment variables (`ConnectionStrings__DefaultConnection`, `Authentication__OpenIdConnect__ClientSecret`, `Authentication__AdminOpenIdConnect__ClientSecret`, `Keycloak__Provisioner__ClientSecret`, `OTEL_EXPORTER_OTLP_ENDPOINT`, `OTEL_SERVICE_NAME`). Local client secrets stay in user-secrets `gateway-bff-local`. The committed localhost Postgres password is documented as a dev-only exception and is not reused in stage or prod files.
10. **Unhandled exceptions stop returning `ex.Message`.** `RupeeWiseException` messages stay, including the 409 balance conflict. Any other server exception is logged with the correlation id and the client receives a generic error string. Domain status codes do not change.
11. **Active sessions are a gauge, not a table.** The gauge counts `AuthTickets` whose `ExpiresUtc` is in the future, tagged by scheme. The callback caches the count for 15 seconds and must not throw. No migration.
12. **Admin metrics sit next to the existing log and audit row.** `EntitlementService.LogAction` also increments `rupeewise.admin.actions` and, for grant and revoke, `rupeewise.entitlements.changes`. The audit table remains the record an operator searches. Metrics are counters, not a second audit log.

## Packages

Gateway (`Gateway/Gateway.csproj`):

- `Serilog.AspNetCore` 9.0.0
- `OpenTelemetry.Extensions.Hosting` 1.10.0
- `OpenTelemetry.Instrumentation.AspNetCore` 1.10.1
- `OpenTelemetry.Instrumentation.Http` 1.10.0
- `OpenTelemetry.Exporter.OpenTelemetryProtocol` 1.10.0
- `OpenTelemetry.Exporter.Prometheus.AspNetCore` — pin the 1.10 build that restores on `net8.0`. A beta tag is acceptable if that exporter has no stable 1.10 package. The scrape format is Prometheus text.

Server (`RupeeWise.Server/RupeeWise.Server.csproj`):

- The same OpenTelemetry packages
- `AspNetCore.HealthChecks.NpgSql` 8.0.2
- Serilog.AspNetCore 9.0.0 is already referenced

New test project `Gateway.Tests` (xUnit, `Microsoft.AspNetCore.Mvc.Testing` 8.0.34), added to `RupeeWise.sln`. Gateway top-level statements gain `public partial class Program` so the factory can host it. Rate limits in that factory are lowered only by test configuration.

No compose service is added. A collector is optional and external.

## Log and metric names

Log properties, both services: `Service`, `CorrelationId`, `TraceId`, `SpanId`, `UserId`, `AdminId`.

Meters:

- Built-in ASP.NET Core HTTP metrics supply request count, latency, and error status. Do not duplicate them.
- `RupeeWise.Gateway`: `rupeewise.token_refresh` (tags `result` = success|failure, `grant` = refresh_token|authorization_code), `rupeewise.sessions.active` (tag `scheme`), `rupeewise.admin.actions` (tag `action`), `rupeewise.entitlements.changes` (tag `action` = grant|revoke).
- The token-refresh counter comes from a `DelegatingHandler` on the OIDC and Keycloak HTTP clients. It may read `grant_type` from the form. It must not read or log `client_secret`, `code`, `refresh_token`, or `access_token`.

## Implementation order

1. Save this plan as `docs/phase-5-hardening.md` with status `in progress`.
2. **Structured logging and correlation, Gateway first.** Replace `AddJsonConsole` with Serilog compact JSON. Enrich every event with the correlation id and the current activity ids. After `UseAuthentication`, push `UserId` for the user cookie and `AdminId` for the admin cookie. Log one completion line per request: method, path, status, elapsed milliseconds. Skip `/health`, `/ready`, and `/metrics` at Information. Add the redaction policy. Forward `traceparent` and `tracestate` beside `X-Correlation-ID` in `UserAccessTokenTransformProvider`.
3. **Same logging on the server.** Replace the text console and file templates with compact JSON. Read `X-Correlation-ID` with the same 1–64 character allow-list, echo it, and push it with `TraceId`, `SpanId`, and the existing `UserId`. Do not log the bearer. Generic body for non-domain exceptions.
4. **Rate limits.** Gateway policies from the table above, enabled after authentication and after CSRF. Server product-write policy after authentication, partitioned by `sub`. Both read the limits from configuration. Tests that are not about limiting keep the default 120, which the current suite does not reach.
5. **Metrics and optional export.** Register the meters, the token handler, the session gauge, and the admin counters. Map `/metrics` only when the flag is on. Add OTLP export only when the endpoint is set. Wire AspNetCore and HttpClient tracing so a proxy call is one trace across both processes.
6. **Health.** Server `/health` and `/ready`. Gateway `/ready` gains Keycloak discovery and the server liveness URL. Both health routes stay anonymous and outside the product and admin policies.
7. **Refresh lock and concurrency tests.** Add the `SessionTokenRefresher` per-user lock. Confirm or add the Duende per-session lock. Add the single-flight token test. Re-run the existing xmin conflict test. Add 20 parallel `GetPaymentMethods` calls on the server factory; all return 200.
8. **Config and docs.** Add Staging and Production appsettings on both hosts. Document secrets, environments, metrics, and health in `docs/dev-setup.md` with a short pointer, not a rewrite. Add `docs/runbook.md`.
9. **Security checks** in the verification list. Fix only failures that are real gaps. Do not relax a control to make a check pass.
10. Update `docs/phase-5-hardening.md` to `implemented` only after the verification below. Stop Gateway, Server, and Vite processes started for the live check. Leave Keycloak running. Do not delete audit rows.

## Verification

### Logging and tracing

- A Gateway request log line is one JSON object and contains `CorrelationId`. It does not contain the query string, a bearer value, or a client secret.
- `GET /api/rupeewise/Expense/GetPaymentMethods` echoes `X-Correlation-ID`. The server log for that call shows the same id and the same `TraceId` as the Gateway proxy span.
- An inbound `traceparent` is forwarded. A missing or malformed correlation id is replaced, not reflected.
- A unit test of the redaction policy turns a property named `refresh_token` into `[redacted]`.

### Rate limiting

- Eleven `GET /bff/login` calls from one IP in a minute: the eleventh is 429 with `Retry-After`. The OIDC callback routes are not counted.
- `POST /bff/logout` without `X-CSRF: 1` is still 403, including when under the limit.
- An authenticated burst of 61 `GET /api/admin/me` in a window returns 429 on the last call. A different admin is not blocked by that bucket.
- The 121st state-changing `/api/rupeewise` call in a window is 429 and writes nothing. A GET of payment methods in the same window still returns 200.

### Security checklist

- Cookie options for `__Host-rw.session` and `__Host-rw.admin`: HttpOnly, Secure always, SameSite Strict, Path `/`. Asserted from configured `CookieAuthenticationOptions`.
- CSRF: state-changing `/bff` and `/api` calls without `X-CSRF: 1` stay 403.
- `/bff/me` JSON has no access token, refresh token, or id token. The proxy request removes `Cookie` and does not copy the bearer onto the browser response.
- IDOR: re-run `RupeeWise.Server.Tests` isolation tests. Another user's bank still returns the existing “does not exist” 400. A stale balance still returns 409.
- Dual entitlement: a server token without `rupeewise_roles` still returns 403 (`ProductRoleTests`). A signed-in Gateway session with no `rupeewise` row still returns 403 from `RequiresRupeeWise` before the proxy. Live check when Keycloak is up: the shell still shows Access Required, and `/admin` still uses its own cookie.
- `appsettings.Staging.json` and `appsettings.Production.json` contain no `Password=` and no non-empty client secret. A test reads those files and fails if they do.
- Realm access-token lifetime stays 300 seconds. This phase does not edit `realm-export.json`.

### Concurrency and a small load check

- Two overlapping `SessionTokenRefresher` calls for one user produce one token POST. Two users can refresh at the same time.
- `Concurrent_deposits_keep_the_committed_balance_and_return_conflict` passes: one 200, one 409, balance is the single committed deposit.
- Twenty parallel authenticated GETs of payment methods on the server factory all return 200.
- If Keycloak, Postgres, Gateway, Server, and Vite are up for the live pass: thirty parallel cookie GETs of `/api/rupeewise/Expense/GetPaymentMethods` return no HTTP 500. Record the status counts. Then the browser check: `document.cookie`, `localStorage`, and `sessionStorage` do not contain a token; both session cookies are HttpOnly.

### Operations

- `GET /health` is 200 on both hosts with Postgres stopped. `GET /ready` is 503 on both while Postgres is stopped, and 200 again after it returns. With Postgres up and Keycloak stopped, Gateway `/ready` is 503 and `/health` is 200.
- With Prometheus enabled, `GET /metrics` includes `rupeewise_admin_actions` or the equivalent Prometheus name after a grant, and `rupeewise_sessions_active`.
- `ASPNETCORE_ENVIRONMENT=Production` starts with empty secret configuration and logs the existing “client secret is empty” warning instead of throwing on startup. It does not serve `/metrics`.

### Runbook (`docs/runbook.md`)

Short procedures, no secrets:

- Grant and revoke `rupeewise` from `/admin`, then confirm the next `/bff/me` and the `AuditLog` row (`action`, actor, target, previous state, new state).
- Read the audit log in the admin search and, for an operator with the database, the `AuditLog` table. Updates and deletes stay rejected.
- Token refresh fails: signs in the log (`result=failure`), the user call becomes 401, and a new login issues a new refresh token. Do not reuse a spent refresh token.
- Keycloak down: `/ready` is 503, `/health` is 200, new login fails, calls with a still-valid access token continue until `exp`.
- Entitlement granted but the product still returns 403: session refresh failed or the token has not picked up `rupeewise_roles`. Check the refresh log, then sign in again. The Gateway row and the Keycloak client role must both be present.
- 429: read `Retry-After`. The limits and the partition key are in configuration.
- 409 on a balance write: the caller retries by reading the balance again. The server does not retry the save.

## Out of scope

Commits. Moving `RupeeWiseException` out of the Gateway project. Removing the localhost password from git history. Redis or any distributed lock. A hosted Jaeger, Tempo, or Prometheus. Changing Keycloak token lifetimes. Public self-registration. Rate limiting reads or the WeatherForecast sample. Merging `/admin` into the shell. New entitlements or products. Killing `devenv` or `VsDebugConsole`.

## Browser check

The shell UI is not redesigned. The live browser pass is only the security checklist: cookie flags, no token in page script storage, Access Required after a missing entitlement, and `/admin` still on its own login. Use the Playwright tools against `https://localhost:7006` with invalid certificates ignored. Create temporary Realm1 users, then delete them. Do not print secrets.
