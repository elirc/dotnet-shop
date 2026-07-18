# Good First Tickets

This is a simulated OSS workflow because the repo is synthetic. Write a short issue comment before coding: what you read, what behavior you expect, what test you will add.

## Ticket 1: Add Checkout Discount Code Length Validation

**Difficulty:** Easy  
**Time:** 30-60 minutes  
**Skills:** FluentValidation, command contracts

**Story:** As an API maintainer, I want checkout discount codes bounded in length so malformed public input is rejected early.

**Why it's a good contribution:** Small blast radius; follows [CheckoutValidator](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L14-L23).

**Acceptance criteria:**

- [ ] `DiscountCode` longer than 64 chars fails validation.
- [ ] Existing checkout validation still passes for null/short code.
- [ ] Test added around validator or pipeline.

**Read first:** [ValidationBehavior.Handle](../../../src/NetShopifyLite.Application/Common/ValidationBehavior.cs#L10-L30) to understand how validators run.

**Files likely touched:** `src/NetShopifyLite.Application/Orders/Checkout.cs`; test project.

**Implementation plan:** Add `When(x => x.DiscountCode is not null, ...)`, test it, run `dotnet test` when SDK exists.

**What could go wrong:** Treating optional code as required.

**Review questions:** Is 64 a product decision? Should code normalization happen here or in domain?

## Ticket 2: Add Invalid Refund Line Error Contract

**Difficulty:** Medium  
**Time:** 1-2 hours  
**Skills:** Error handling, API contracts

**Story:** As an admin client, I want invalid refund line ids to return a predictable problem response.

**Why it's a good contribution:** [RefundOrderHandler.Handle](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L33-L45) uses `Single`, which likely throws a generic exception.

**Acceptance criteria:**

- [ ] Invalid line id does not become a 500.
- [ ] Problem details title/status is documented.
- [ ] Test covers invalid id.

**Read first:** [Program exception handler](../../../src/NetShopifyLite.Api/Program.cs#L55-L79).

**Files likely touched:** refund handler, common exception type, API tests.

**Review questions:** Should invalid line id be 400, 404, or 409?

## Ticket 3: Invalidate Dashboard After Refund

**Difficulty:** Easy  
**Time:** 30 minutes  
**Skills:** React Query, cache invalidation

**Story:** As an admin, I want dashboard metrics to refresh after refunds.

**Why it's a good contribution:** Refund mutation invalidates `orders` only in [OrdersAdmin](../../../frontend/src/App.tsx#L224-L230), while dashboard has its own key in [Dashboard](../../../frontend/src/App.tsx#L132-L133).

**Acceptance criteria:**

- [ ] Refund success invalidates `orders` and `dashboard`.
- [ ] No unrelated queries are invalidated.

**Read first:** [client.refund](../../../frontend/src/api.ts#L49-L53).

**Files likely touched:** `frontend/src/App.tsx`.

**Review questions:** Should products/inventory also refresh after restock?

## Ticket 4: Batch Cart Expiry

**Difficulty:** Medium  
**Time:** 2-4 hours  
**Skills:** background jobs, EF queries

**Story:** As an operator, I want cart expiry to process bounded batches so a backlog does not create a huge transaction.

**Why it's a good contribution:** [CartExpiryService.ExecuteAsync](../../../src/NetShopifyLite.Api/Services/CartExpiryService.cs#L15-L27) loads all expired carts.

**Acceptance criteria:**

- [ ] Expiry processes at most a configured batch size per loop.
- [ ] Log includes batch count.
- [ ] Test or extracted service covers multiple batches.

**Review questions:** What metric tells us backlog exists?

## Ticket 5: Add API Contract Types For Frontend Requests

**Difficulty:** Easy  
**Time:** 1 hour  
**Skills:** TypeScript contracts

**Story:** As a frontend maintainer, I want request body types instead of `unknown`.

**Why it's a good contribution:** [client.createProduct](../../../frontend/src/api.ts#L43-L43) and [client.checkout](../../../frontend/src/api.ts#L47-L47) accept `unknown`.

**Acceptance criteria:**

- [ ] Define `CreateProductRequest`, `CheckoutRequest`, `RefundRequest`.
- [ ] Existing components compile.
- [ ] `npm run build` passes.

**Review questions:** Is hand-written type drift acceptable, or should OpenAPI generation be the next step?

## Ticket 6: Add Low-Stock Ordering

**Difficulty:** Easy  
**Time:** 30 minutes  
**Skills:** EF query shaping

**Story:** As an admin, I want the lowest stock variants first.

**Why it's a good contribution:** Low-stock query uses `Take(20)` without ordering in [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L48-L52).

**Acceptance criteria:**

- [ ] Results order by `Available` ascending.
- [ ] Test or documented query expectation added.
