# Phase 6 — Platform shell

Status: implemented in the working tree. Do not commit unless asked.

The shared screens moved out of `rupeewise.client` into `platform.client`. The browser entry stays `https://localhost:7006/`. In Development the Gateway forwards the shell to `platform.client` on `https://localhost:5173`. Module Federation is the next step, when a second product is built and deployed on its own. This phase does not turn it on.

## Decisions

1. **The host is not a catalog product.** Users with no entitlements still see the empty portal. There is no `common` product row and no entitlement required to load the shell.
2. **The shared header is the shell bar.** Home, the account name, and Sign out live in `platform.client/src/shell/App.tsx`. `rupeewise.client/src/Components/Header.tsx` stays with RupeeWise. It is the product menu for expenses, cards, banks, cash, and groups.
3. **One Vite server and one React copy.** `platform.client` lazy-loads `rupeewise.client/src/App.tsx`. The product has no `BrowserRouter`. Vite aliases `react`, `react-dom`, and `react-router-dom` to the host `node_modules`.
4. **`/admin` stays a separate login.** The admin screen moved to `platform.client/admin.html` and `src/admin/`. `GET /admin` still requires `platform-admin` before any HTML. In Development the Gateway forwards that authorized request to Vite's `/admin.html`. The anonymous shell forwarder does not serve `/admin.html`. The shell does not link to `/admin`. The product cookie still cannot call `/api/admin`.
5. **Outside Development** the Gateway serves `platform.client/dist`, including `admin.html` for `GET /admin`.

No Keycloak change, no database migration, no new entitlement, and no Gateway CORS policy.
