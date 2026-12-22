# Phase 4 — Unified Shell and RupeeWise feature parity

Status: implemented. Playwright on 2026-12-19 covered anonymous shell load, session cookies, entitlement grant and revoke, admin separation, CSRF, banks, cards, cash, expense filters, balance reversal, and sign-out. Every check passed.

The browser entry becomes `https://localhost:7006/`. The Gateway keeps owning `/api`, `/bff`, and `/admin`. It serves the React shell for every other page. The shell reads `GET /bff/me` and mounts RupeeWise only when `entitlements` contains `rupeewise`. Product calls go to `/api/rupeewise/*` with `X-CSRF: 1` on writes. The browser never sees a token. `/admin` stays the separate Gateway page.

Nothing is committed unless asked. No GatewayDb or RupeeWiseDb migration. No Keycloak change. The Postgres password stays in `appsettings.json`. Client secrets stay in user-secrets.

## Decisions

1. **Monorepo `React.lazy`, not Module Federation.** The shell and the product compile in the existing `rupeewise.client` Vite app, so there is one React copy and one dev server. Module Federation would add a second origin, a remote entry, and shared-scope versioning for a single product that already lives in this repo. A later product can be another lazy import behind the same entitlement check without rewriting the shell.
2. **Session state is one React context. No Redux or Zustand.** `SessionProvider` holds the `/bff/me` payload. Expense, bank, card, and cash screens keep their own `useState`. Toasts stay on the existing `callToast` helper.
3. **The product is a route, not a second router.** `rupeewise.client/src/shell/` owns the only `BrowserRouter`. `App.tsx` becomes the lazy product root. Its routes are relative and mounted at `/rupeewise/*`. A second `BrowserRouter` is not nested.
4. **Single origin is the Gateway.** In Development, a catch-all `Map("/{**path}")` with route order `int.MaxValue` forwards unmatched requests to the Vite server at `https://localhost:5173` (HTTP forwarder, dev-cert allowed, WebSocket included). `MapFallback` is not used here: its nonfile constraint skips paths whose last segment contains a dot, so `main.tsx` never reached Vite. The catch-all is lowest priority, so `/api/rupeewise/**`, `/bff/**`, `/admin` page routes, `/health`, `/ready`, `/swagger`, and the OIDC callbacks still win. Before it proxies, it serves an existing file under `Gateway/wwwroot` (for example `/admin/admin.js`), because a matched endpoint skips the static-file middleware. Paths that start with `/api`, `/bff`, `/swagger`, `/health`, `/ready`, or an OIDC callback and are not a real wwwroot file return 404 instead of being proxied. Vite `server.hmr.clientPort` is `7006` so the browser opens the socket on the Gateway. The Vite `/api` → `7105` proxy is removed. Outside Development, the Gateway serves `rupeewise.client/dist` and falls back to `index.html`. People open `https://localhost:7006/`, not port 5173.
5. **Two additive response fields, no new endpoints.** `ExpenseResponse` does not include the expense id, and `CashInfo` does not include the wallet id, so the UI cannot call delete, add, or deduct. Add `Id` to both DTOs from the existing entity key. No migration. No change to auth, filters, or balance rules.
6. **403 is a screen, 401 is a login redirect.** A signed-in user with no `rupeewise` entitlement sees the portal empty state. A direct `/rupeewise/*` visit renders “Access Required” and does not load the product module. A later API 403, including a mid-session revoke, switches the mounted product to that same screen. A 401 from `/bff/me` or a product call navigates to `/bff/login?returnUrl=` plus the current path and query. `LocalReturnUrl` already accepts those local paths.
7. **`/admin` is not linked from the shell.** Sign-out posts to `/bff/logout` with `X-CSRF: 1`. Platform admin remains a separate cookie and a separate page.
8. **Bootstrap runs once when the product mounts.** `POST /api/rupeewise/bootstrap` is idempotent per user and creates the default groups. `AddDefaultExpenseGroups` is the same server path and does nothing after onboarding, so it does not get a second button.
9. **Bank and card lists also expose `Id`.** `GetAllBanksInfo` and `GetAllCardsInfo` did not return the payment id, so the add-expense pane could not match `paymentId` to a balance. `BankInfo` and `CardInfo` gain `Id` from the existing payment key. No migration.
10. **`POST /bff/logout` stays a 302** unless `Accept` contains `application/json`. The shell sends that header, reads `redirectUrl`, and navigates to Keycloak end-session. A request without that header still redirects, which is the Phase 1 behavior. The registered post-logout URI is unchanged.

## Shell structure

```
rupeewise.client/
  index.html                      script entry → /src/shell/main.tsx
  vite.config.ts                  drop the /api proxy; HMR clientPort 7006
  src/shell/main.tsx              createRoot
  src/shell/App.tsx               SessionProvider, shell bar, routes
  src/shell/session.tsx           GET /bff/me, 401 redirect
  src/shell/Portal.tsx            one card per entitled known product
  src/shell/AccessRequired.tsx    “Access Required”
  src/shell/products.ts           { rupeewise: { title, path } }
  src/api/http.ts                 axios, base paths /api/rupeewise/*, CSRF, 401/403
  src/App.tsx                     lazy product root (existing screens)
  src/Components/Router.tsx       relative <Routes>, no BrowserRouter
```

`src/main.tsx` remains only as a re-export comment is unnecessary; the HTML entry moves. The refresh preamble import stays on the shell entry because the Gateway-served page is not transformed as a Vite HTML file when the fallback streams Vite’s `index.html`. Keep the existing preamble plugin.

Shell bar, on every shell route: link to `/`, display name from `/bff/me`, Sign out. Product `Header` stays inside `/rupeewise` for Expense, Card, Bank, Expense Group, and Cash. Links become React Router `<Link>` targets under `/rupeewise/...`.

Catalog is static. An entitlement code other than `rupeewise` renders as a card with no route. Only `rupeewise` is lazy-loaded:

```tsx
const RupeeWiseApp = lazy(() => import("../App"));
```

`RequireProduct` checks `entitlements` before rendering `Suspense`. The dynamic import does not run when the code is absent.

## Gateway change

After `MapControllers`, Development registers the low-priority catch-all above. It calls YARP `IHttpForwarder` to `https://localhost:5173` only after wwwroot files are served and reserved prefixes are rejected. The HttpClient accepts the ASP.NET dev certificate only in Development.

Non-Development uses static files from `rupeewise.client/dist` and `MapFallbackToFile("index.html")`. A missing dist returns 404 with a one-line message. No new YARP route is added to `appsettings.json`, so the product cluster and `RequiresRupeeWise` stay as they are.

## API client

`src/api/http.ts` is the only product HTTP entry.

- `withCredentials: true`. No `Authorization` header. No token read or write. `localStorage` and `sessionStorage` are not used.
- URLs are absolute to the Gateway: `/api/rupeewise/Expense/...`, `/api/rupeewise/Bank/...`, `/api/rupeewise/Card/...`, `/api/rupeewise/Cash/...`, `/api/rupeewise/ExpenseGroup/...`, `/api/rupeewise/bootstrap`.
- Request interceptor sets `X-CSRF: 1` on POST, PUT, PATCH, and DELETE.
- 401: `window.location.assign("/bff/login?returnUrl=" + encodeURIComponent(path + search))`.
- 403: set a module flag the product root reads, then reject. The root renders `AccessRequired` and does not throw.
- Other errors: toast `response.data.error` (the server JSON is `{ error, status }`). The current client reads `data.message`, which is empty.

Replace direct `axios` imports in `AddExpense`, `AddGenericRecord`, `ViewExpenses`, and `ViewGenericRecords`.

## Screens and endpoints

Existing screens keep working after the prefix change: add/view/edit/delete for cards, banks, and expense groups; add expense; list all expenses.

| Work | UI | Endpoint |
| --- | --- | --- |
| Expense filters | Tabs All / Bank / Card / Cash on `ViewExpenses` | `GET .../Expense/GetAllExpensesInfo`, `GetBankExpensesInfo`, `GetCardExpensesInfo`, `GetCashExpensesInfo` |
| Delete expense | Button on each expense. Checkbox “Reverse the balance”, sent as `updateAmount` | `DELETE .../Expense/DeleteExpenseInfo?expenseId=&updateAmount=` |
| Add-expense pane | Replace the placeholder. Show the selected source balance and the latest expenses for that source | Balance from `GetAllBanksInfo`, `GetAllCardsInfo`, or `GetCashInfo`, matched to `paymentId`. Recent rows from the matching expense list |
| Bank modals | Deposit, Withdraw, Transfer on the bank list. Show the current balance from `GetBankInfo` before submit. Reload the list after | `POST DepositBankAmount` `{ accountNumber, amount }`, `WithdrawBankAmount` (same body), `TransferBankAmount` `{ fromBankAccount, toBankAccount, amount }`, `GET GetBankInfo?accountNumber=` |
| Card summary and repayment | Each card shows `availableLimit`. A summary lists `GetAllCardLimits` (name → limit). Repay modal posts and shows the returned limit | `GET GetAllCardLimits`, `POST CardRepayment` `{ cardNumber, repaymentAmount }` |
| Cash wallets | New nav item and `/rupeewise/cash`. Create, list, add, deduct, delete. Empty state when the list is empty | `POST AddCashInfo` `{ amount }` returns the id. `GET GetCashInfo`. `POST AddCash` and `DeductCash` `{ id, amount }`. `DELETE DeleteCashInfo?cashId=` |
| First visit | Product mount | `POST .../bootstrap` once. Failure is a toast, not a crash |
| Groups | No new button | `AddDefaultExpenseGroups` stays unwired on purpose (server no-ops after bootstrap) |

Await delete before refetch in `ViewGenericRecords` (today both fire together). Empty lists say there are no records and link to the add screen. 409 “The balance was updated by another request.” is an error toast. 400 “does not exist” is an error toast.

`CashInfo` and `ExpenseResponse` gain `public int Id`. Cash constructor copies `cashMaster.Id`. Expense constructor copies `expenseMaster.Id`. JSON adds `id`. Existing tests that do not assert the exact property set stay valid. If a snapshot asserts the old shape, update that assertion only.

## Docs

- Add `docs/phase-4-unified-shell.md` with this plan and status `implemented` only after browser verification.
- In `docs/dev-setup.md`, replace the “do not start the client” note with: open `https://localhost:7006/`. Vite on 5173 is the Gateway’s upstream, not the browser entry. Product calls use the Gateway. `/admin` is still a separate sign-in.

## Out of scope

Commits. New products or YARP routes. Merging `/admin` into the shell. Entitlement rule changes. Reworking Keycloak. Database migrations. Module Federation. A global client store. Printing secrets, passwords, or tokens. Killing `devenv` or `VsDebugConsole`.

## Implementation order

1. Add `Id` to `ExpenseResponse` and `CashInfo`. Build `RupeeWise.Server`.
2. Add `src/api/http.ts` and point existing product calls at `/api/rupeewise/*`. Remove the Vite `/api` proxy.
3. Add the shell (`session`, portal, Access Required, shell bar, lazy `/rupeewise/*`). Point `index.html` at `src/shell/main.tsx`. Make product routes relative and switch header links to `<Link>`.
4. Gateway development catch-all and Vite HMR `clientPort` 7006. Confirm `/admin`, `/bff/me`, and `/api/rupeewise` are still Gateway endpoints, and `/admin/admin.js` is still served from wwwroot.
5. Expense filters, delete with reversal, and the add-expense balance pane.
6. Bank deposit, withdraw, and transfer modals.
7. Card limit summary and repayment.
8. Cash wallet page.
9. Empty states, toasts, and the delete-then-refresh fix. Docs.
10. Browser verification below. Stop only the Gateway, Server, and Vite processes started for that check.

## Verification

Keycloak stays on 8080. Start Server with `SpaProxyLaunchEnabled=false`, Gateway, and `npm run dev` from `rupeewise.client`. Use Playwright on `https://localhost:7006` with `ignoreHTTPSErrors`. Create temporary Realm1 users through the admin API, grant and revoke from `/admin`, then delete the users and any scratch password file. Do not print secrets.

1. **Anonymous.** `GET /` returns the shell HTML (not the old Gateway 404). `GET /bff/me` is 401. The portal load redirects to `/bff/login?returnUrl=%2F`.
2. **Signed in, no entitlement.** `/bff/me` is 200 and `entitlements` is `[]`. The portal shows the empty state. `/rupeewise/viewexpense` shows “Access Required” and does not request the product chunk’s expense API. `document.cookie`, `localStorage`, and `sessionStorage` hold no token.
3. **Grant.** After a platform admin grants `rupeewise`, the same browser’s next `/bff/me` includes `rupeewise`. The portal card opens `/rupeewise`. Network shows `POST /api/rupeewise/bootstrap` with `X-CSRF: 1`, then payment-method and category GETs return 200.
4. **CSRF.** A product POST without `X-CSRF` is 403 and writes nothing. The same POST with the header succeeds.
5. **Banks.** Create two accounts. Deposit, withdraw, and transfer. Reloaded balances match. `GetBankInfo` is called for the account in the modal.
6. **Cards.** Create a card. The summary shows its limit. Repayment increases `availableLimit` to the returned value.
7. **Cash.** Create a wallet, add, deduct, and delete. The list updates. Empty state shows after the last delete.
8. **Expenses.** Add one bank, one card, and one cash expense. All / Bank / Card / Cash each call their endpoint and show the matching rows. The add screen’s left pane shows the selected source balance and recent expenses, and the old placeholder text is gone.
9. **Delete.** Delete with reversal restores the source balance. Delete without reversal leaves it. A 409 from a stale balance is a toast.
10. **Revoke.** Revoke `rupeewise`. The next product call becomes the Access Required screen. The module does not blank the page with an uncaught error. `/admin` still renders the Gateway admin page from its own login, and the shell has no admin link.
11. **Sign out.** `POST /bff/logout` with `X-CSRF: 1` ends the session. The next `/bff/me` is 401.

Server test suite is re-run only if the DTO change breaks a compile or an assertion. Do not claim a fresh run otherwise.
