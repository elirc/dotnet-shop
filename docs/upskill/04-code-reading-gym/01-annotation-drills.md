# Annotation Drills

For each drill, annotate inputs, outputs, dependencies, invariants, side effects, failure modes, and one test you would add.

## Drill 1: Checkout Orchestration

**Annotate:** [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L27-L90)

| Prompt | Your notes |
| --- | --- |
| Inputs | `CheckoutCommand`, idempotency key, cart id, customer id, email, discount. |
| Outputs | `OrderDto`; persisted order/idempotency record. |
| Dependencies | `IAppDbContext`, `IPaymentProvider`. |
| Invariants | Empty carts cannot checkout; inventory must reserve before order save; payment success changes order to paid. |
| Side effects | Inventory mutation, fake payment call, order insert, discount usage increment. |
| Failure modes | Missing cart, empty cart, insufficient inventory, payment failure, duplicate idempotency key race. |

**Rubric:** Basic: names inputs/outputs. Solid: separates validation from domain invariants. Strong: identifies transaction/idempotency race questions and proposes an integration test.

## Drill 2: Order Refund State

**Annotate:** [Order.Refund](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L128-L148)

Focus on why `FinancialStatus` changes after line-level mutation and why timeline events matter for auditability.

**Rubric:** Basic: explains paid-only refund. Solid: explains partial vs full refund. Strong: notices provider refund happens in application before domain mutation in [RefundOrderHandler.Handle](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L41-L58).

## Drill 3: EF Mapping And Query Filters

**Annotate:** [AppDbContext.OnModelCreating](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L30-L44) and [CreateSoftDeleteFilter](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L46-L52)

Ask: Which entities get `IsDeleted` filters? What happens to admin reports that need deleted rows?

**Rubric:** Basic: describes soft delete. Solid: explains global filters. Strong: proposes how to bypass filters safely for audit screens.

## Drill 4: React Query Mutation

**Annotate:** [OrdersAdmin](../../../frontend/src/App.tsx#L224-L262)

Find query keys, mutation body, invalidation, UI state, and missing confirmation states.

**Rubric:** Basic: finds `orders` query. Solid: explains invalidation after refund. Strong: catches that dashboard data may also be stale after refund.

## Drill 5: Auth Token Boundary

**Annotate:** [Login](../../../frontend/src/App.tsx#L40-L67), [api](../../../frontend/src/api.ts#L17-L31), and [AuthController.Login](../../../src/NetShopifyLite.Api/Controllers/AuthController.cs#L18-L43)

Trace where secrets exist: password in form, token response, localStorage, Authorization header, refresh-token DB hash.

**Rubric:** Basic: follows token. Solid: explains bearer auth. Strong: identifies localStorage/XSS risk and refresh-token revocation behavior.
