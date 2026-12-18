# Local setup

This is the Keycloak login path for a development machine. It uses Rancher Desktop for the Keycloak container, then three processes: the expense API, the Gateway, and `gatewayui`.

`rupeewise.client` (https://localhost:5173) is a separate UI. It does not use Keycloak. Do not start it for this setup.

Postgres is not part of this setup. Both .NET projects have Postgres connection strings, and **Get payment methods** does not read the database.

## Prerequisites

- .NET 8 SDK
- Node.js 20 or newer
- Rancher Desktop, with the container engine set to **dockerd** (Moby)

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

Sign in with username `admin` and password `admin`. That account exists only in the `master` realm, for the admin console. It is not a user of the app, and signing in to `gatewayui` with it fails.

The compose file does not mount a volume and does not import a realm. Stopping the container keeps its data. Removing the container (`docker rm`, or `docker compose down` followed by a new container) deletes the realm and every user, and you repeat the import and user steps below.

## 2. Import the realm

The realm file is `Gateway/realm-export.json`. It defines realm `Realm1`, the public client `gateway-frontend` (redirect `http://localhost:3500/*`), and the realm role `user`. It contains no users.

1. In the admin console, click the realm name at the top left (`master`).
2. Choose **Create realm**.
3. Under **Resource file**, choose `Gateway/realm-export.json`.
4. Confirm the name is `Realm1`, then create it.

Check the import by opening [http://localhost:8080/realms/Realm1/.well-known/openid-configuration](http://localhost:8080/realms/Realm1/.well-known/openid-configuration). It should return JSON whose `issuer` is `http://localhost:8080/realms/Realm1`.

Leave the imported clients as they are. `gatewayui` is hard-coded to realm `Realm1`, client `gateway-frontend`, and `http://localhost:8080`. Self-registration is off.

## 3. Create a user

Stay in realm `Realm1`. The realm dropdown is at the top left.

1. Open **Users** and create a user. A username such as `testuser` is fine.
2. Set **Email**, **First name**, and **Last name**, and turn **Email verified** on. If you leave those empty, Keycloak stops the first login and asks the user to complete a profile.
3. Save the user.
4. Open the **Credentials** tab, set a password, and turn **Temporary** off. Save and confirm. Keycloak stores a hash, so this password cannot be looked up later. Set a new one here if it is forgotten.
5. Open **Role mapping**, choose **Assign role**, and assign the realm role `user`. If the list shows client roles, switch the filter to realm roles.

`gatewayui` accepts any password you set here. There is no shared demo password in the repo.

The **Get payment methods** button only requires a signed-in user. The realm role `user` is what the Gateway's WeatherForecast sample requires, so assign it anyway.

## 4. Trust the local HTTPS certificate

The UI calls the Gateway at `https://localhost:7006`. Trust the .NET development certificate once:

```powershell
dotnet dev-certs https --trust
```

Restart the browser after trusting it. An untrusted certificate makes the button fail in the browser even when the Gateway is running.

## 5. Run the three projects

Start Keycloak first, then these three. Each one stays running in its own terminal. Use the repository root for the `dotnet` commands.

### Expense API

`RupeeWise.Server` must listen on `https://localhost:7105`. The Gateway forwards to that address. The server redirects HTTP to HTTPS, so the `http` profile on port 5029 is the wrong target.

Its launch profile would also start `rupeewise.client`. Turn that off:

```powershell
dotnet run --project .\RupeeWise.Server\RupeeWise.Server.csproj --launch-profile https -p:SpaProxyLaunchEnabled=false
```

Swagger opens at `https://localhost:7105/swagger`. You can close that tab. The check that matters is the button in `gatewayui`.

### Gateway

Use the `https` profile. The `http` profile listens only on port 5064, and the UI calls port 7006.

```powershell
dotnet run --project .\Gateway\Gateway.csproj --launch-profile https
```

This listens on `https://localhost:7006` and `http://localhost:5064`. A signed-in call to `/api/rupeewise/...` is authenticated, then forwarded to `https://localhost:7105/api/...`.

### gatewayui

```powershell
cd .\gatewayui
npm install
npm run dev
```

Vite serves the UI at [http://localhost:3500](http://localhost:3500). `npm install` is only required the first time, or after dependencies change.

## 6. Check the login

1. Open [http://localhost:3500](http://localhost:3500). The page redirects to the **Realm1** sign-in screen.
2. Sign in as the user you created. Do not use `admin`.
3. The page should say **Signed in as** that username.
4. Choose **Get payment methods**.

A successful call shows:

```json
{
  "Card": 1,
  "Bank": 2,
  "Cash": 3
}
```

## When something fails

| What you see | What to fix |
| --- | --- |
| `localhost:8080` does not load | Rancher Desktop is not running, or the container is still starting. Check `docker ps` and `docker logs keycloak`. |
| `docker` is not recognized | Rancher Desktop is on containerd. Switch **Container Engine** to **dockerd** and open a new terminal. |
| Sign-in page is not Realm1, or the realm URL 404s | The realm was not imported. Repeat step 2. A new container does not keep the previous realm. |
| Keycloak asks you to update your profile | The user has no email or name. Add them in **Users**, or fill in the form once. |
| Keycloak asks you to change the password | **Temporary** was left on. Set the password again with **Temporary** off. |
| `admin` / `admin` is rejected by `gatewayui` | That account is only for the admin console. Use the Realm1 user from step 3. |
| The button fails with connection refused on port 7006 | The Gateway is not running, or it was started with the `http` profile. Start it with `--launch-profile https`. |
| The browser reports a certificate error for port 7006 | Run `dotnet dev-certs https --trust` and restart the browser. |
| The Gateway returns 401 | The request has no Bearer token. Sign in through `gatewayui` again. |
| The Gateway returns 502, or the browser is sent to port 7105 | `RupeeWise.Server` is not listening on `https://localhost:7105`. Start it with the `https` profile. |
| Visual Studio also opens https://localhost:5173 | The server's launch profile starts `rupeewise.client`. For this setup, use the `dotnet run` command in step 5, which sets `SpaProxyLaunchEnabled=false`. |
