# Local setup

This is the Keycloak login path for a development machine. It uses Rancher Desktop for the Keycloak container, then four processes: the expense API, the Gateway, the Vite dev server for the shell, and the Vite dev server for the RupeeWise product.

The Gateway is the backend-for-frontend. The browser talks only to the Gateway. Keycloak tokens stay on the server, and the browser receives an opaque `__Host-rw.session` cookie.

Open the app at [https://localhost:7006/](https://localhost:7006/). In Development the Gateway forwards the shell to Vite on `https://localhost:5173`, forwards `/remotes/rupeewise/` to the product Vite on `https://localhost:5174`, and proxies `/api/rupeewise` to the expense API. Use port 7006 in the browser. `/admin` is a separate sign-in, and the shell does not link to it.

Postgres is required. The Gateway uses `GatewayDb` for sessions, the product catalog, entitlements, and the audit log. The expense API uses `RupeeWiseDb`. **Get payment methods** does not read the expense database. Connection strings stay in each project's `appsettings.json`.

## Prerequisites

- .NET 8 SDK
- Node.js and npm, for `platform.client` and `rupeewise.client`
- Rancher Desktop, with the container engine set to **dockerd** (Moby)
- PostgreSQL on `localhost:5432`, with databases `GatewayDb` and `RupeeWiseDb`

Containerd does not provide the `docker` command this guide uses. In Rancher Desktop, open **Preferences → Container Engine**, choose **dockerd**, and restart when it asks you to. Open a new terminal and check:

```powershell
docker version
```

The client and the server sections should both return. `docker compose version` should return as well.

## 1. Start Keycloak

From the repository root:

```powershell
docker compose -f RupeeWise-docker-compose.yml up -d
```

The compose file starts Keycloak 26.5.0 in `start-dev` mode and publishes it on `127.0.0.1:8080` only. The admin console is [http://localhost:8080](http://localhost:8080).

The first start takes a minute. Follow it with:

```powershell
docker logs -f keycloak
```

Wait until the log says Keycloak is listening, then open the admin console.

Sign in with username `admin` and password `admin`. That account exists only in the `master` realm, for the admin console. It is not a user of the app.

The compose file does not mount a volume and does not import a realm. Stopping the container keeps its data. Removing the container (`docker rm`, or `docker compose down` followed by a new container) deletes the realm and every user, and you repeat the import and user steps below.

## 2. Import the realm

The realm file is `Gateway/realm-export.json`. It defines realm `Realm1`, the confidential client `gateway-frontend` (redirect `https://localhost:7006/signin-oidc`, post-logout redirect `https://localhost:7006/signout-callback-oidc`), the bearer-only product client `rupeewise`, the admin client `gateway-admin`, and the service-account client `gateway-provisioner`. It contains no client secrets. The only user in the file is the provisioner service account. Self-registration is off (`registrationAllowed` is false). There is no public sign-up page.

1. In the admin console, click the realm name at the top left (`master`).
2. Choose **Create realm**.
3. Under **Resource file**, choose `Gateway/realm-export.json`.
4. Confirm the name is `Realm1`, then create it.

Check the import by opening [http://localhost:8080/realms/Realm1/.well-known/openid-configuration](http://localhost:8080/realms/Realm1/.well-known/openid-configuration). It should return JSON whose `issuer` is `http://localhost:8080/realms/Realm1`.

If this machine already has `Realm1` from the old public client, do not recreate the container. In realm `Realm1`, open **Clients → gateway-frontend** and set:

- Client authentication: On
- Standard flow: On
- Valid redirect URIs: `https://localhost:7006/signin-oidc`
- Valid post logout redirect URIs: `https://localhost:7006/signout-callback-oidc`
- Web origins: empty
- Advanced → Proof Key for Code Exchange Code Challenge Method: `S256`
- Advanced → Use refresh tokens: On

Open the **Credentials** tab and copy the client secret. Store it only in user secrets:

```powershell
dotnet user-secrets set "Authentication:OpenIdConnect:ClientSecret" "<secret>" --project .\Gateway\Gateway.csproj
```

A fresh import also generates a secret. Copy that one the same way. Do not commit it.

The import also creates `gateway-admin` and `gateway-provisioner`. Copy each client's secret from its **Credentials** tab into user secrets. Leave the values blank in `appsettings.json`.

```powershell
dotnet user-secrets set "Authentication:AdminOpenIdConnect:ClientSecret" "<secret>" --project .\Gateway\Gateway.csproj
dotnet user-secrets set "Keycloak:Provisioner:ClientSecret" "<secret>" --project .\Gateway\Gateway.csproj
```

`gateway-admin` uses redirect `https://localhost:7006/admin/signin-oidc` and post-logout redirects `https://localhost:7006/admin/signout-callback-oidc` and `https://localhost:7006/admin/login`. `rupeewise` is bearer-only and has client roles `user` and `admin`. `gateway-frontend` has a mapper named `rupeewise-roles` that copies those roles into the `rupeewise_roles` claim. `gateway-provisioner` is a service account with full scope turned off. Its user `service-account-gateway-provisioner` needs the `realm-management` client roles `manage-users`, `view-users`, `query-users`, `manage-clients`, and `view-clients`, and those same five roles must be scope mappings on `gateway-provisioner`. Roles assigned only on the user stay out of the provisioner token, and admin changes then fail. If an import says that service account already exists, assign the roles on the existing user and add the scope mappings. Do not remove the container to retry the import.

If this machine already has `Realm1`, leave the container in place and add any of those clients that are missing. Match the settings above, then store the two new secrets.

## 3. Create a user

Stay in realm `Realm1`. The realm dropdown is at the top left. Create the first account here. After a platform admin exists, further users are created on `/admin` and start with no product access. The app has no profile editor.

1. Open **Users** and create a user. A username such as `testuser` is fine.
2. Set **Email**, **First name**, and **Last name**, and turn **Email verified** on. If you leave those empty, Keycloak stops the first login and asks the user to complete a profile.
3. Save the user.
4. Open the **Credentials** tab, set a password, and turn **Temporary** off. Save and confirm. Keycloak stores a hash, so this password cannot be looked up later. Set a new one here if it is forgotten.
5. Open **Role mapping**, choose **Assign role**, and assign the realm role `user`. If the list shows client roles, switch the filter to realm roles.

The realm role `user` is only the WeatherForecast sample role. It does not grant access to RupeeWise. Product calls stay forbidden until a platform admin grants the `rupeewise` client role.

To make someone a platform admin, open that user, choose **Role mapping**, filter by clients, and assign `platform-admin` from the `gateway-admin` client. After that person signs in at `https://localhost:7006/bff/login`, the products hub shows an Admin portal card. The role does not grant product access. Create this role on at least one account before you use the admin portal.

## 4. Trust the local HTTPS certificate

The browser calls the Gateway at `https://localhost:7006`. Trust the .NET development certificate once:

```powershell
dotnet dev-certs https --trust
```

Restart the browser after trusting it. The first start of each Vite server also exports a certificate, `platform.client` for `https://localhost:5173` and `rupeewise.client` for `https://localhost:5174`.

## 5. Apply the database migrations

Neither host migrates on startup. From the repository root:

```powershell
dotnet ef database update --project .\Gateway\Gateway.csproj
dotnet ef database update --project .\RupeeWise.Server\RupeeWise.Server.csproj
```

The first command creates the Gateway tables in `GatewayDb`. The second creates the expense tables in `RupeeWiseDb`.

The user-isolation migration deletes existing expense, payment, and group rows in `RupeeWiseDb` the first time it is applied. Later updates do not delete those rows. `GatewayDb` audit rows are append-only. Leave them in place.

## 6. Run the four processes

Start Keycloak first, then these four. Each one stays running in its own terminal. Use the repository root for the `dotnet` commands.

Use the launch profiles below. `--no-launch-profile` ignores the URLs in `launchSettings.json`, and the process then listens on `http://localhost:5000` unless `ASPNETCORE_URLS` is set.

### Expense API

`RupeeWise.Server` must listen on `https://localhost:7105`. The Gateway forwards to that address. The server redirects HTTP to HTTPS, so the `http` profile on port 5029 is the wrong target.

Its launch profile would also start `platform.client`. Turn that off and start Vite yourself in the next section:

```powershell
dotnet run --project .\RupeeWise.Server\RupeeWise.Server.csproj --launch-profile https -p:SpaProxyLaunchEnabled=false
```

Swagger opens at `https://localhost:7105/swagger`. You can close that tab.

### Gateway

Use the `https` profile. The session cookie is `Secure`, so the `http` profile on port 5064 cannot complete login.

```powershell
dotnet run --project .\Gateway\Gateway.csproj --launch-profile https
```

This listens on `https://localhost:7006` and `http://localhost:5064`. The profile opens Swagger. The app is still [https://localhost:7006/](https://localhost:7006/). A signed-in call to `/api/rupeewise/...` is authenticated with the session cookie, then forwarded to `https://localhost:7105/api/...` with a bearer token.

### Shell and product (Vite)

`platform.client` is the shared shell. `rupeewise.client` is the RupeeWise product, built and served on its own. The shell loads it at runtime from `/remotes/rupeewise/remoteEntry.js`. The repository root `package.json` has no `dev` script. Leave ports 5173 and 5174 out of the browser.

```powershell
cd .\platform.client
npm ci
npm run dev
```

```powershell
cd .\rupeewise.client
npm ci
npm run dev
```

`npm ci` is only needed the first time in each project, and again after that project's dependencies change. The shell listens on `https://localhost:5173`. The product listens on `https://localhost:5174`. The Gateway forwards page requests to the shell and `/remotes/rupeewise/` to the product. Both hot-reload sockets use port 7006. `/admin` is a route in the shell. It is not a second HTML entry.

## 7. Check the login

Both Vite servers must be running before you open the shell.

1. Open [https://localhost:7006/](https://localhost:7006/). A missing session redirects to [https://localhost:7006/bff/login](https://localhost:7006/bff/login) and then the **Realm1** sign-in screen.
2. Sign in as the user you created. Do not use `admin`.
3. The gateway returns through `/bff/signed-in`, then opens the page you asked for. Open [https://localhost:7006/bff/me](https://localhost:7006/bff/me). The JSON includes `userId`, `username`, `name`, `email`, `entitlements`, and `platformAdmin`. A new user has `"entitlements": []` and `platformAdmin` false.
4. With no entitlement, the portal says `No products are assigned to this account.` A direct visit to `/rupeewise` shows the heading `Access Required`.
5. The end-user cookie is `__Host-rw.session`. It is HttpOnly, Secure, SameSite=Strict, and Path=/. The access token is not in the browser.
6. `GET https://localhost:7006/api/rupeewise/Expense/GetPaymentMethods` with that cookie returns 403 until a platform admin grants `rupeewise`. After the grant, the same signed-in browser gets the payment methods on the next call. Opening the product once calls `POST /api/rupeewise/bootstrap`, which creates the groups Grocery, Eat Out, and Entertainment. State-changing calls also need the header `X-CSRF: 1`.
7. `POST https://localhost:7006/bff/logout` with `X-CSRF: 1` clears the cookie and redirects to Keycloak's end-session endpoint. The same request with `Accept: application/json` returns `{ "redirectUrl" }` so the shell can navigate there.

A platform admin uses the same sign-in. After `/bff/login`, the products hub shows an Admin portal card beside any entitled products. Open it, or go to [https://localhost:7006/admin](https://localhost:7006/admin). `/admin/login` only redirects into `/bff/login`. The session is still `__Host-rw.session`. From that page you can create users, grant or revoke `rupeewise`, enable or disable a product, and search the audit log. A new user has no product access. A password is not stored in the audit log. An account without `platform-admin` does not see the card. A direct visit to `/admin` says that the account is not a platform admin, and `/api/admin` returns HTTP 403 with an empty body.

A successful payment-methods call shows:

```json
{
  "Card": 1,
  "Bank": 2,
  "Cash": 3
}
```

`GET /health` on either host is process liveness. The body is the plain text `Healthy` or `Unhealthy`, not JSON, and the check does not call dependencies. Gateway `GET /ready` checks GatewayDb, Keycloak discovery, and the expense API `GET /health`, each with a 2 second timeout. The expense API `GET /ready` checks RupeeWiseDb. A cold Keycloak discovery can miss that 2 second limit while Keycloak is up, so `/ready` returns 503 and the next call returns 200. Staging and production files leave connection strings and client secrets empty; a deploy supplies `ConnectionStrings__DefaultConnection`, `Authentication__OpenIdConnect__ClientSecret`, `Authentication__AdminOpenIdConnect__ClientSecret`, `Keycloak__Provisioner__ClientSecret`, and optionally `OTEL_EXPORTER_OTLP_ENDPOINT`. In Development, `GET /metrics` is anonymous on each host. Staging and production leave it off. Development also writes compact JSON logs under each project's `Logs/` folder. Query strings are not logged. Rate limits, metrics, and log fields are in [runbook.md](runbook.md).

## When something fails

| What you see | What to fix |
| --- | --- |
| `localhost:8080` does not load | Rancher Desktop is not running, or the container is still starting. Check `docker ps` and `docker logs keycloak`. |
| `docker` is not recognized | Rancher Desktop is on containerd. Switch **Container Engine** to **dockerd** and open a new terminal. |
| Sign-in page is not Realm1, or the realm URL 404s | The realm was not imported. Repeat step 2. A new container does not keep the previous realm. |
| There is no sign-up link | Realm1 self-registration is off. Create the user in the Keycloak console, or on `/admin` after a platform admin exists. |
| Keycloak asks you to update your profile | The user has no email or name. Add them in **Users**, or fill in the form once. |
| Keycloak asks you to change the password | **Temporary** was left on. Set the password again with **Temporary** off. |
| `admin` / `admin` is rejected by the app | That account is only for the admin console. Use the Realm1 user from step 3. |
| Login fails with `invalid_client` | The client secret in user secrets does not match the Credentials tab. Set it again. |
| Correlation error on the way back from Keycloak | The redirect URI on `gateway-frontend` is not exactly `https://localhost:7006/signin-oidc`. |
| The browser reports a certificate error for port 7006 | Run `dotnet dev-certs https --trust` and restart the browser. |
| `GET /bff/me` returns 401 | The session cookie is missing. Sign in through `/bff/login` again. |
| Product calls return 403 | The user has no active `rupeewise` entitlement. Sign in as a platform admin, open the Admin portal, and grant it. |
| `/admin` says the account is not a platform admin | The signed-in account does not have the `gateway-admin` client role `platform-admin`. `/api/admin` returns 403 with an empty body. Assign that role in the Keycloak console, then sign in again. |
| `POST /bff/logout` returns 403 | The request is missing `X-CSRF: 1`. |
| Sign-in returns 429 | Login is limited to 10 requests per 60 seconds for the same address. Wait for `Retry-After`. The other limits are in [runbook.md](runbook.md). |
| The shell is blank, or `npm run dev` is missing | Run `npm run dev` from `platform.client` and from `rupeewise.client`. The shell does not compile the product. The repository root has no `dev` script. |
| The process listens on port 5000 | The launch profile was skipped. Start the host again with the `https` profile in step 6. |
| The Gateway returns 502, or the browser is sent to port 7105 | `RupeeWise.Server` is not listening on `https://localhost:7105`. Start it with the `https` profile. |
| `GET /ready` returns 503 | A dependency in that host's readiness check failed, or Keycloak discovery took longer than 2 seconds. Retry once while Keycloak, Postgres, and the expense API are up. `GET /health` can still be 200. The body is the text `Unhealthy`. |
| A browser tab opens on port 5173 or on Swagger | The app address is `https://localhost:7006/`. The `https` profiles open Swagger, and the server profile can start Vite from `platform.client`. The `dotnet run` command in step 6 sets `SpaProxyLaunchEnabled=false` so the server does not open a second browser. |
