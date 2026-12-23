# Phase 7 — Module Federation

Status: implemented in the working tree. Do not commit unless asked.

`platform.client` and `rupeewise.client` are separate Vite apps. The browser entry stays `https://localhost:7006/`. The host loads the RupeeWise product at runtime from `/remotes/rupeewise/remoteEntry.js` and mounts it on `/rupeewise/*`. Leaving that route unmounts it.

## Decisions

1. **The host is still not a catalog product.** An account with no entitlements still sees the empty portal. There is no second product in this phase.
2. **One React and one router.** `react`, `react-dom`, `react/jsx-runtime`, `react/jsx-dev-runtime`, `react-router`, and `react-router-dom` are shared singletons. The product has no `BrowserRouter`. The host owns the only one.
3. **The remote stays on the Gateway origin.** In Development the Gateway forwards `/remotes/rupeewise/` to `https://localhost:5174` before the shell catch-all. Outside Development it serves `rupeewise.client/dist` at that path and does not fall through to the shell `index.html`. No Gateway CORS policy was added.
4. **The projects do not import each other's source.** Product CSS loads with the remote. An API 403 still renders Access Required from the product, with the same copy as the shell route gate. `/admin` stays the host's separate `platform-admin` entry.

No Keycloak change, no database migration, no new entitlement, and no auth-cookie change.

Phase 4's decision to skip federation, and Phase 6's decision to keep one Vite server, stay in those documents.
