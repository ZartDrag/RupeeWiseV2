# Operations runbook

Short procedures for the Gateway (`https://localhost:7006`) and the expense API (`https://localhost:7105`). No secrets belong in this file, in logs, or in chat.

Local setup is in [dev-setup.md](dev-setup.md). Phase 5 behavior is in [phase-5-hardening.md](phase-5-hardening.md).

## Environments and secrets

Development reads user secrets for the Gateway client secrets (`gateway-bff-local`). Staging and production `appsettings` files leave connection strings and client secrets empty. Supply them as environment variables:

- `ConnectionStrings__DefaultConnection` on each host
- `Authentication__OpenIdConnect__ClientSecret`
- `Authentication__AdminOpenIdConnect__ClientSecret`
- `Keycloak__Provisioner__ClientSecret`
- `OTEL_EXPORTER_OTLP_ENDPOINT` and `OTEL_SERVICE_NAME` only when a collector is deployed

An empty connection string still lets the process start. `/ready` returns 503 until Postgres answers. An empty client secret logs the existing warning and does not print the secret. Metadata is required to use HTTPS only when that host's authority URL starts with `https://`.

Do not set `OTEL_DOTNET_EXPERIMENTAL_OTLP_RETRY=disk` on OpenTelemetry.Exporter.OpenTelemetryProtocol 1.10.0. That exporter has advisory GHSA-4625-4j76-fww9 unless disk retry is given an explicit directory, and this deploy does not use disk retry. The app exports OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set.

`GET /metrics` exists only when `Observability:Prometheus:Enabled` is true. Development turns it on. Staging and production leave it off. It is anonymous and is not a product route. Keep it off the public network.

## Health

| Call | Meaning |
| --- | --- |
| `GET /health` on either host | Process is up. Does not check Postgres or Keycloak. |
| Gateway `GET /ready` | GatewayDb, Keycloak discovery (2s), and `GET {expense API}/health`. Any failure is 503. |
| Expense API `GET /ready` | RupeeWiseDb. Failure is 503. |

Logs are one compact JSON object per event, with `CorrelationId`, `TraceId`, `SpanId`, and `UserId` or `AdminId` when a session is present. Query strings are not logged. Properties whose names contain token, secret, password, cookie, or authorization are redacted, except boolean flags whose names end in `Present`, `Attached`, or `Forwarded`. Development also writes `Logs/log-.json` for seven days. Staging and production write stdout only.

The Gateway forwards `X-Correlation-ID` and W3C `traceparent` / `tracestate` on the product proxy. A missing or malformed correlation id is replaced with a new id.

## Grant and revoke `rupeewise`

1. Sign in at `/bff/login` with an account that has the `gateway-admin` client role `platform-admin`. Open the Admin portal on the products hub, or go to `/admin`. The session is `__Host-rw.session`.
2. Select the user. In Entitlements, set the user id, product `rupeewise`, and role `user` or `admin`. Grant, or Revoke.
3. The user signs in again (or waits for the session refresh). `GET /bff/me` lists `rupeewise` only after both of these are true: a Gateway entitlement row, and the Keycloak client role `rupeewise_roles` on the access token. `platformAdmin` is separate from that list.
4. The Audit section shows the row. The action is `Grant` or `Revoke`. It includes the actor, the target user, the product, the previous state, and the new state.

The same row is in GatewayDb table `AuditLog` (`Action`, `ActorUserId`, `TargetUserId`, `ProductCode`, `PreviousState`, `NewState`, `Reason`, `Detail`). The table is append-only. Updates and deletes are rejected. Do not delete audit rows to tidy a check.

`/api/admin` accepts that same product session only when the account has `platform-admin`. Any other product session receives 403.

## Token refresh fails

The log line for the token endpoint includes `result=failure`. The product call then returns 401. A new login issues a new refresh token. Do not reuse a spent refresh token (`refreshTokenMaxReuse` is 0). Access tokens stay at 300 seconds.

`SessionTokenRefresher` holds a per-user lock inside one process so two refreshes do not both present the same single-use refresh token. Different users do not block each other. A second Gateway instance does not share that lock.

## Keycloak is down

Gateway `/ready` is 503. `/health` is 200. New login fails because the authorize redirect cannot reach Keycloak. A call that still has an unexpired access token continues until `exp`. After that, the user must sign in again once Keycloak is back. The expense API `/ready` does not check Keycloak.

## Entitlement was granted but the product returns 403

The Gateway row and the Keycloak role can disagree. Check the refresh log for that user. If refresh failed, or the access token does not yet contain `rupeewise_roles`, sign the user in again. Both the Gateway entitlement and the Keycloak client role must be present. A session with no `rupeewise` row is 403 from the Gateway before the proxy. The expense API checks `rupeewise_roles` again and also returns 403 when the role is missing.

## 429 Too many requests

The body is `{"error":"Too many requests.","status":429}` and the response includes `Retry-After`. Wait that long. Limits are fixed windows in `RateLimiting` (defaults below). Authenticated calls partition by the `sub` claim. Anonymous calls partition by the connection's remote address. `X-Forwarded-For` is ignored unless `RateLimiting:TrustForwardedHeaders` is true.

| Policy | Routes | Default |
| --- | --- | --- |
| Auth | `GET /bff/login`, `GET /admin/login` | 10 per 60s per address |
| Logout | `POST /bff/logout`, `POST /api/admin/logout` | 30 per 60s |
| Admin | `/api/admin/**` | 60 per 60s per signed-in user id |
| Product writes | `POST` / `PUT` / `PATCH` / `DELETE` under `/api/rupeewise/**` and the same methods on the expense API | 120 per 60s per user id |

Reads, health, ready, metrics, OIDC callbacks, and signed-in pages are not limited. A missing `X-CSRF: 1` on a state-changing `/api` or `/bff` call is 403 and is not counted. Gateway and expense API counters are separate.

## 409 on a balance write

The body says the balance was updated by another request. Read the balance again and submit the new amount. The server does not retry the save.
