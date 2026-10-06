# Testing Strategy

## What exists (counted from source, `main` @ `3ae906a`)

| Project | References | Tests | What they cover |
| --- | --- | --- | --- |
| `tests/NetShopifyLite.UnitTests` | `NetShopifyLite.Domain` only | 4 `[Fact]`s: [InventoryTests](../../../tests/NetShopifyLite.UnitTests/InventoryTests.cs#L9-L35) (reserve/commit/release arithmetic, over-reserve throws) and [OrderStateMachineTests](../../../tests/NetShopifyLite.UnitTests/OrderStateMachineTests.cs#L10-L44) (partial refund sets `PartiallyRefunded` plus a timeline event; a pending order cannot be fulfilled) | Domain entities only, with plain `new` and no database |
| `tests/NetShopifyLite.IntegrationTests` | `NetShopifyLite.Api` | 1 `[Fact]`: [Health_endpoint_returns_success](../../../tests/NetShopifyLite.IntegrationTests/HealthCheckTests.cs#L20-L29) | Boots the API with `WebApplicationFactory<Program>` against a Testcontainers Postgres and calls `GET /healthz` |
| `frontend` | none | 0 | Only `npm run typecheck` / `npm run build` in [CI](../../../.github/workflows/ci.yml#L1-L35) |

No handler (Application layer) test exists at all. None of checkout, refund, product creation, validation, idempotency or the exception-to-status mapping is tested.

## Where the next tests belong

| Rule you want to pin | Cheapest layer | Why |
| --- | --- | --- |
| Order/refund/fulfillment transitions, `Money` arithmetic, `DiscountCode.Calculate` | Unit (Domain) | Pure objects, already referenced by the unit project |
| Validators such as `CheckoutValidator` | Unit, after adding an Application project reference | `new CheckoutValidator().Validate(cmd)` needs no host |
| Handler orchestration: idempotency replay, payment-failure release, missing-cart status | Integration (Testcontainers) | Handlers use EF `Include`, unique indexes and `xmin` concurrency, which only real Postgres reproduces |
| HTTP contract: 400/401/403/409/500 mapping in [Program](../../../src/NetShopifyLite.Api/Program.cs#L55-L79) | Integration through `factory.CreateClient()` | The mapping lives in middleware |

Blocker for every integration test: the repo has no EF migrations, and Development startup runs `MigrateAsync` followed by seed queries ([SeedData](../../../src/NetShopifyLite.Infrastructure/Persistence/SeedData.cs#L14-L19)). Add a migration first, or the host is likely to fail before your test runs.

## Exercises

1. **Goal:** pin `DiscountCode.Calculate` edge cases. **Check:** you have a unit test for each early-return branch in [DiscountCode.Calculate](../../../src/NetShopifyLite.Domain/Sales/DiscountCode.cs#L36-L49): not started, expired, usage limit reached, below minimum spend. Each one asserts `Money.Zero`. One more case asserts that a 10% code on 33.33 USD gives 3.33, from `decimal.Round(..., 2)`.
2. **Goal:** expose the missing stock commit. **Check:** write a unit test that reserves 2, then asserts `OnHand` is still 10 and `Reserved` is 2. Then explain in one sentence why [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L59-L74) never moves `Reserved` into `OnHand`. It never calls `CommitReserved`.
