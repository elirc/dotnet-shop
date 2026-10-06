# Architecture Critique

## Strongest Choices

| Choice | Evidence | Why it helps |
| --- | --- | --- |
| Domain methods enforce key transitions | [Order.Refund](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L128-L148) and [Order.MarkPaymentSucceeded](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L89-L97) | Prevents controllers/handlers from setting financial status casually. |
| Thin controllers | [OrdersController](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L10-L29) | Keeps HTTP concerns separate from use cases. |
| Explicit persistence mapping | [AppDbContext](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L30-L161) | Makes indexes, owned values, filters visible. |
| Fake provider behind interface | [FakePaymentProvider](../../../src/NetShopifyLite.Infrastructure/Payments/FakePaymentProvider.cs#L6-L37) | Lets learners test side-effect success/failure/delay. |

## Prioritized Improvements

0. **Fix the inventory lifecycle and ship a migration first.** Evidence: `CommitReserved` has no callers, so paid checkouts never reduce `OnHand`. The repo also ships no `Migrations/` folder even though [SeedData](../../../src/NetShopifyLite.Infrastructure/Persistence/SeedData.cs#L14-L19) calls `MigrateAsync`. These are correctness and runnability bugs, not design preferences, so they come before items 1–5.
1. **Define payment reconciliation for checkout.** Evidence: [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L59-L88). The DB writes already share one `SaveChangesAsync` transaction. The gap is the payment call that runs before it. Migration: add integration tests, persist a pending order or payment intent first, consider an outbox. Rollback: keep the old handler behind a feature branch.
2. **Normalize API error contracts.** Evidence: [Program](../../../src/NetShopifyLite.Api/Program.cs#L55-L79) and [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L37-L39). Migration: introduce typed exceptions and tests.
3. **Add resource authorization before multi-tenant work.** Evidence: [AddInfrastructure](../../../src/NetShopifyLite.Infrastructure/DependencyInjection.cs#L41-L44). Migration: write policy service and cross-resource rejection tests.
4. **Move dashboard aggregation toward SQL/read models.** Evidence: [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L22-L46). Migration: start with query projections and indexes.
5. **Batch and instrument background jobs.** Evidence: [CartExpiryService.ExecuteAsync](../../../src/NetShopifyLite.Api/Services/CartExpiryService.cs#L15-L27). Migration: extract service, add batch setting, test run-once behavior.

## Confirmed vs Hypothesis

Confirmed from code: role-only admin policy, localStorage tokens, in-memory dashboard aggregation, unbounded cart expiry query, reserved stock never committed, cart not consumed by checkout, no migrations. Hypotheses: checkout inconsistency under crash, SQL N+1 cost, and production auth risk severity; these require tests or threat modeling to prove.

## If I Owned This For Three Months

Month 1: compile/test backend in CI, define API error contracts, add missing checkout/refund integration tests. Month 2: harden auth, transaction strategy, and dashboard query shape. Month 3: add OpenAPI-generated frontend types, operational metrics, and a proper contributor guide.
