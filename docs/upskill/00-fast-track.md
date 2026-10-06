# Fast Track

This is the weekend path. It gets you from zero to one trace, one safe contribution, and one design tradeoff.

## Commands

| Command | Status | Notes |
| --- | --- | --- |
| `docker compose up -d` | inferred | Docker is available, and services are declared in [docker-compose](../../docker-compose.yml#L1-L30), but the command was not run during doc generation. |
| `dotnet restore` / `dotnet test` | not run | The original docs pass had no .NET SDK. No later docs pass has run these either. See [verification log](08-reference/verification-log.md). |
| `dotnet ef database update ...` (from the root README) | inferred, and incomplete | There is no `Migrations/` folder anywhere in `src/`. `database update` has nothing to apply. At startup, `SeedData.SeedAsync` calls `MigrateAsync` and then queries `UserAccounts` ([SeedData](../../src/NetShopifyLite.Infrastructure/Persistence/SeedData.cs#L14-L19)), so expect a missing-table error until you add a migration. You need the `dotnet-ef` tool to run `dotnet ef migrations add InitialCreate --project src/NetShopifyLite.Infrastructure --startup-project src/NetShopifyLite.Api`. |
| `cd frontend; npm install` | verified | Completed after an earlier `npm ci` timeout. |
| `cd frontend; npm run build` | verified | Passed TypeScript and Vite production build. |
| `cd frontend; npm audit --omit=dev` | verified | Passed with zero production vulnerabilities. |

## First 10 Files

1. [README](../../README.md) - intended run instructions.
2. [Program](../../src/NetShopifyLite.Api/Program.cs#L15-L111) - middleware and service graph.
3. [AddInfrastructure](../../src/NetShopifyLite.Infrastructure/DependencyInjection.cs#L16-L48) - database/auth/payment registrations.
4. [AppDbContext](../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L15-L161) - data model and EF mapping.
5. [Order](../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L35-L183) - state machine and timeline.
6. [CheckoutHandler.Handle](../../src/NetShopifyLite.Application/Orders/Checkout.cs#L27-L90) - main purchase use case.
7. [OrdersController](../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L10-L29) - route boundary.
8. [App](../../frontend/src/App.tsx#L16-L264) - React route shell and pages.
9. [api](../../frontend/src/api.ts#L21-L55) - client contract and auth header.
10. [OrderStateMachineTests](../../tests/NetShopifyLite.UnitTests/OrderStateMachineTests.cs#L8-L45) - existing domain tests. The whole suite is 5 `[Fact]`s: 2 here, 2 in `InventoryTests`, and 1 Testcontainers health check in `HealthCheckTests`.

## Trace One Flow

Trace storefront checkout:

1. React calls `client.checkout` from [Storefront](../../frontend/src/App.tsx#L83-L95).
2. The client posts to `/orders/checkout` in [client.checkout](../../frontend/src/api.ts#L47-L47).
3. [OrdersController.Checkout](../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L20-L21) sends a MediatR command.
4. [CheckoutHandler.Handle](../../src/NetShopifyLite.Application/Orders/Checkout.cs#L27-L90) loads the cart, reserves inventory, creates order, calls fake payment, and saves.
5. [Order.MarkPaymentSucceeded](../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L89-L97) changes financial state and appends a timeline event.

## One Small Safe Change

Add a validation rule that `CheckoutCommand.DiscountCode` must be at most 64 characters. Read [CheckoutValidator](../../src/NetShopifyLite.Application/Orders/Checkout.cs#L14-L23), add the rule, then add a unit or handler-level validation test. This is safe because it changes input validation only and does not alter persistence shape.

**Check:** the unit project has no validator tests yet. It holds only `InventoryTests` and `OrderStateMachineTests`, 4 `[Fact]`s in total. Your test can call `new CheckoutValidator().Validate(command)` directly, with no host or database. It should assert `IsValid == false` for a 65-character code and `IsValid == true` for `null`. Right now `tests/NetShopifyLite.UnitTests/NetShopifyLite.UnitTests.csproj` references only `NetShopifyLite.Domain`. Your PR has to add a `ProjectReference` to `NetShopifyLite.Application`, and that one-line change is part of the ticket.

## Teach-Back

Explain, out loud or in notes:

- What is the difference between request validation and domain invariant here?
- Why is idempotency stored separately from orders?
- What happens to reserved inventory when fake payment fails? And when it succeeds? Search the repo for callers of `InventoryLevel.CommitReserved` ([InventoryModels.cs](../../src/NetShopifyLite.Domain/Inventory/InventoryModels.cs#L49-L55)). There are none, so after a successful checkout the stock stays `Reserved` and `OnHand` never goes down.

## What This Skips

It skips migrations, WebApplicationFactory debugging, real auth hardening, deployment, and architecture critique. Do not mistake a successful weekend path for production readiness.
