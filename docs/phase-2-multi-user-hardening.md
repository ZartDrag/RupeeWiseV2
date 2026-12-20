# Phase 2 — RupeeWise multi-user hardening

Status: implemented.

## What is confirmed

`RupeeWise.Server` (`https://localhost:7105`, `http://localhost:5029`) has no authentication. `Program.cs` calls `UseAuthorization` and does not call `UseAuthentication`. No controller has `[Authorize]`. Postgres database is `RupeeWiseDb`. There is no `UserId` column.

The Gateway already requires a session for `/api/rupeewise/{**catch-all}`, strips the cookie, and forwards `Authorization: Bearer`. The rewrite is `/api/{**catch-all}`, so `POST /api/rupeewise/bootstrap` arrives at the server as `POST /api/bootstrap`. Keycloak access tokens for `gateway-frontend` include audience `gateway-api` because that client’s default scope `api-audience` adds it. Issuer is `http://localhost:8080/realms/Realm1`. `sub` is a UUID. This phase does not change the Gateway.

`RupeeWiseException` and `ExceptionHandlingMiddleware` live under `Gateway/` but use the `RupeeWise.Server` namespace. The server project references the Gateway project because of that. Leave the reference. Do not add a foreign key to `GatewayDb`.

### Entities

| Entity | Table | Notes |
| --- | --- | --- |
| `PaymentMaster` | `PaymentMasters` | TPT root. Only `Id`. Cards, banks, and cash share this identity. |
| `CardMaster` | `CardMasters` | `Name`, `CardNumber`, `Limit`, `AvailableLimit`, `BillingCycle`. Balance column is `AvailableLimit`. |
| `BankMaster` | `BankMasters` | `AccountNumber`, `BankName`, `Balance`. No `Name`. |
| `CashMaster` | `CashMasters` | `Amount` only. |
| `ExpenseMaster` | `ExpenseMasters` | `PaymentId`, `ExpenseGroupId`. FKs stay inside `RupeeWiseDb`. |
| `ExpenseGroupMaster` | `ExpenseGroupMasters` | `Name`, `Limit`, `Category`. Lookup and delete are by name. |

DTOs have no `UserId` field. `ExpenseInfo.PaymentId` is the payment-source id the write path must check.

### Endpoints this phase will scope

All of these get `[Authorize]`. Missing or invalid bearer returns 401. A body field named `UserId` is never read.

- `ExpenseController` `api/Expense`: `AddExpenseInfo`, `GetAllExpensesInfo`, `GetBankExpensesInfo`, `GetCardExpensesInfo`, `GetCashExpensesInfo`, `DeleteExpenseInfo`, `GetPaymentMethods`, `GetPaymentSources`
- `CardController` `api/Card`: `AddUpdateCardInfo`, `GetAllCardLimits`, `GetAllCardsInfo`, `DeleteCardInfo`, `CardRepayment`
- `BankController` `api/Bank`: `AddUpdateBankInfo`, `GetAllBanksInfo`, `GetBankInfo`, `DepositBankAmount`, `WithdrawBankAmount`, `TransferBankAmount`, `DeleteBankInfo`
- `CashController` `api/Cash`: `AddCashInfo`, `GetCashInfo`, `DeleteCashInfo`, `AddCash`, `DeductCash`
- `ExpenseGroupController` `api/ExpenseGroup`: `AddUpdateExpenseGroup`, `AddDefaultExpenseGroups`, `GetAllExpenseGroups`, `DeleteExpenseGroupInfo`, `GetExpenseCategories`

New: `POST /api/bootstrap` (`POST /api/rupeewise/bootstrap` through the Gateway).

`GetPaymentMethods` and `GetExpenseCategories` do not read user rows. They still require a valid token. Swagger stays anonymous in Development so the UI can load. The React app on port 5173 is out of scope. Its Vite proxy still calls port 7105 with no bearer, so those screens will 401 until a later phase sends them through the Gateway.

## Decisions

1. **`UserId` is `Guid`, taken only from the `sub` claim.** `MapInboundClaims = false` so the claim stays `sub`. `ICurrentUserService` is scoped, reads `IHttpContextAccessor`, and throws if `sub` is missing or not a UUID. `SaveChanges` stamps `UserId` on every added `PaymentMaster`, `ExpenseMaster`, and `ExpenseGroupMaster`, and rejects an update that would change `UserId` to someone else.
2. **One `UserId` column on the payment root.** Cards, banks, and cash inherit it through TPT. A second copy on the child tables can drift, so it is not added. Indexes: `PaymentMasters(UserId)`, `ExpenseMasters(UserId)`, `ExpenseGroupMasters(UserId)`.
3. **Unique `(UserId, Name)` goes on `ExpenseGroupMasters` only.** That is the table whose name is the business key and whose `UserId` is on the same table. Card `Name` and bank `AccountNumber` stay unique per user in the existing command checks, which become per-user because of the query filter. A SQL unique constraint cannot span `CardMasters.Name` and `PaymentMasters.UserId`. Card numbers and account numbers stay non-unique globally so two users can store the same label.
4. **Global query filters** on `PaymentMaster`, `ExpenseMaster`, and `ExpenseGroupMaster`: `e => e.UserId == currentUser.UserId`. EF applies the payment filter to card, bank, and cash queries. Do not add a second filter on the derived types. `FindAsync` ignores filters, so `FindCashAsync` becomes a filtered `FirstOrDefault`. No `IgnoreQueryFilters`.
5. **Missing and other-user rows stay 400.** Current commands already throw `RupeeWiseException` 400 when the row is absent. The filter makes another user’s id look absent, so the response does not reveal that the row exists. `AddExpenseInfo` checks `PaymentId` and `ExpenseGroupId` explicitly before insert, and checks that the payment’s runtime type matches `PaymentMethod`.
6. **`xmin` on `CardMaster`, `BankMaster`, and `CashMaster`.** `UseXminAsConcurrencyToken()` uses the Postgres system column. No new balance column. A conflict becomes `RupeeWiseException` 409 inside the transaction helper. No automatic retry, so a concurrent update cannot overwrite the first writer.
7. **One transaction per balance-changing operation.** `Repository.ExecuteInTransactionAsync` uses `CreateExecutionStrategy` and `BeginTransactionAsync`. The outer method commits. Inner card, bank, and cash helpers used by expense create/delete keep their current “do not save yet” behavior. Wrapped operations: expense create, expense delete (with and without reversal), bank deposit, withdraw, transfer, card repayment, cash add, cash deduct.
8. **Greenfield migration wipes product rows, then adds `NOT NULL` columns.** There is no user to backfill. The migration deletes `ExpenseMasters`, then `CardMasters`, `BankMasters`, `CashMasters`, then `PaymentMasters`, then `ExpenseGroupMasters`, then adds the columns and `UserOnboarding`. Local expense data in `RupeeWiseDb` is discarded. `GatewayDb` is not touched.
9. **Bootstrap is once per user.** `UserOnboarding(UserId pk, SeededAt timestamptz)`. `POST /api/bootstrap` inserts Grocery (1000, Essential), Eat Out (4000, Essential), and Entertainment (3000, Non Essential) from the existing `ExpenseGroups` config, plus the onboarding row, in one transaction. A later call sees the row and does nothing, even if a group was deleted. A concurrent duplicate hits the primary key and is treated as a no-op. `AddDefaultExpenseGroups` calls the same method so the old route cannot seed a second set.
10. **Structured `UserId` logging uses the existing Serilog pipeline.** After authentication, push `UserId` into `LogContext`. Do not log the bearer token.

## Packages and config

Add to `RupeeWise.Server.csproj`:

- `Microsoft.AspNetCore.Authentication.JwtBearer` **8.***

Add to `RupeeWise.Server/appsettings.json`:

```json
"Authentication": {
  "JwtBearer": {
    "Authority": "http://localhost:8080/realms/Realm1",
    "Audience": "gateway-api",
    "RequireHttpsMetadata": false
  }
}
```

JwtBearer’s configuration manager is the local JWKS cache. It loads `{Authority}/.well-known/openid-configuration` and the `jwks_uri`, then reuses the keys. No extra cache package. `RequireHttpsMetadata` is false because local Keycloak is HTTP. Validate issuer, audience, and lifetime.

New test project `RupeeWise.Server.Tests` (xUnit, `Microsoft.AspNetCore.Mvc.Testing` 8.*), added to the solution. `Program.cs` gets `public partial class Program` so the factory can boot the app. The test host replaces JwtBearer with a test scheme that reads `X-Test-User`. Production does not register that scheme.

## Files

1. **JWT and current user**
   - `RupeeWise.Server/Auth/ICurrentUserService.cs`
   - `RupeeWise.Server/Auth/CurrentUserService.cs`
   - `RupeeWise.Server/Program.cs` — JwtBearer, authentication middleware, `[Authorize]` is on the controllers, log enricher
   - `RupeeWise.Server/appsettings.json`
   - `RupeeWise.Server/RupeeWise.Server.csproj`
   - Each existing controller, plus the new bootstrap controller: `[Authorize]`
2. **Schema, filters, stamp**
   - `DAO/PaymentMaster.cs`, `DAO/ExpenseMaster.cs`, `DAO/ExpenseGroupMaster.cs` — `Guid UserId`
   - `DAO/CardMaster.cs`, `DAO/BankMaster.cs`, `DAO/CashMaster.cs` — xmin token configured in the context, not a CLR balance field beyond what Npgsql requires
   - `DAO/UserOnboarding.cs`
   - `RupeeWiseDbContext.cs` — filters, indexes, unique `(UserId, Name)`, xmin, `SaveChanges` stamp
   - `Migrations/<timestamp>_AddUserIsolation.cs` generated by `dotnet ef`, including the wipe
   - Design-time factory so `dotnet ef` can construct the context without an HTTP user
3. **Ownership, transactions, bootstrap**
   - `Repository/IRepository.cs`, `Repository/Repository.cs` — transaction helper, filtered cash lookup
   - `Commands/ExpenseCommands.cs` — explicit payment and group check, transaction
   - `Commands/BankCommands.cs`, `CardCommands.cs`, `CashCommands.cs`, `ExpenseGroupCommands.cs` — transactions on balance writes; group seed delegates to bootstrap
   - `Commands/BootstrapCommands.cs` and `Controllers/BootstrapController.cs`
4. **Tests**
   - `RupeeWise.Server.Tests` — two-user isolation, ownership, bootstrap no-op, concurrent balance update

## Increments

1. JWT + `ICurrentUserService` + authorize + log enricher. Unauthenticated `GET /api/Expense/GetPaymentMethods` returns 401.
2. Entities, migration, query filters, `SaveChanges` stamp. Apply the migration to `RupeeWiseDb`.
3. Ownership checks, transactions, xmin → 409.
4. Bootstrap endpoint and the old default-group route.
5. Test project and the four checks below.

## Verification

Against local Postgres, using the test host (two fixed user ids, rows deleted afterward):

- **Two-user isolation.** User A creates a bank, a card, a cash row, an expense group, and an expense. User B’s list endpoints return empty. User B’s `GetPaymentSources` does not include A’s ids.
- **Ownership.** User B posts an expense whose `PaymentId` and `ExpenseGroupId` belong to A. Response is 400. No expense row and no balance change for A.
- **Bootstrap.** First `POST /api/bootstrap` creates the three groups and one `UserOnboarding` row. Second call leaves the counts unchanged. A user who deletes Entertainment and calls again does not get the group back.
- **Concurrent balance.** Two contexts load the same bank, both deposit, both save. One save succeeds. The other raises the concurrency exception and the API maps it to 409. The stored balance equals the first deposit only.

Also confirm a request with no bearer is 401, and a request whose bearer audience is not `gateway-api` is 401 when Keycloak is up. Do not print tokens or passwords.

## Risks

- The migration deletes existing `RupeeWiseDb` product rows. `GatewayDb` is untouched.
- Sequential integer ids remain guessable. Isolation depends on the filter and the explicit write check, not on hiding ids.
- `xmin` protects lost updates. It does not serialize two deposits into a summed balance. The loser gets 409 and must retry.
- Expense create is one transaction only if the inner payment helpers do not call `SaveAsync`. The expense overloads already skip that save. The controller-facing repay, deposit, withdraw, and cash methods save inside the new transaction.
- `ExecuteDelete` in EF Core 8 honors query filters. `FindAsync` does not. The cash lookup is the one `FindAsync` call and it will be replaced.
- The React client will 401 on `/api/*` after this phase. Rewiring it to the Gateway is not part of this phase.
- A query-filter expression that calls `ICurrentUserService.UserId` throws if something queries the database without a user. Controllers are behind `[Authorize]`. The design-time factory supplies `Guid.Empty` and does not query.
