# Systematic Debugging

Use this loop: reproduce -> narrow layer -> hypothesize -> test cheaply -> fix root cause -> add regression coverage.

## Scenario: Checkout Returns 500

**Reproduction:** POST `/api/v1/orders/checkout` with a cart id that does not exist.

**First question:** Is this a validation failure, domain conflict, or unexpected exception?

**Narrowing path:**

1. Controller is thin: [OrdersController.Checkout](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L20-L21).
2. Handler throws `InvalidOperationException("Cart not found.")` in [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L37-L39).
3. Exception middleware maps only validation, domain, unauthorized specially in [Program](../../../src/NetShopifyLite.Api/Program.cs#L55-L79), so this likely becomes 500.

**Useful probes:** breakpoint in exception handler; API integration test asserting problem status; structured log for exception type.

**Likely root causes:** application uses generic exception for not found; no not-found exception mapping.

**Regression test to add:** WebApplicationFactory test posts missing cart id and expects 404 or 400 after you define the contract.

**Senior lesson:** Debugging includes contract design. Do not just change status code; decide what clients should rely on.

## Scenario: Dashboard Gets Slow

**Reproduction:** Seed thousands of orders in a date range and load dashboard.

**First question:** Is the slowness SQL, materialization, or React rendering?

**Narrowing path:**

1. [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L22-L26) loads all matching orders and lines.
2. [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L28-L46) groups in memory.
3. [Dashboard](../../../frontend/src/App.tsx#L132-L156) renders compact data, so server aggregation is the first suspect.

**Useful probes:** EF query logging, stopwatch around handler, SQL `EXPLAIN`, browser network timing.

**Likely root causes:** unbounded date range, in-memory aggregation, missing indexes on `CreatedAt`/status.

**Regression test to add:** Integration or performance smoke test with a fixed order count and upper-bound query count.

**Senior lesson:** "It works on seed data" is not evidence of read-model scalability.

## Scenario: Refund Button Succeeds But Dashboard Stays Stale

**Reproduction:** Refund an order on `/admin/orders`, then navigate to dashboard without hard refresh.

**First question:** Is server state correct and client cache stale?

**Narrowing path:**

1. Refund mutation invalidates `orders` only in [OrdersAdmin](../../../frontend/src/App.tsx#L224-L230).
2. Dashboard query key is `dashboard` in [Dashboard](../../../frontend/src/App.tsx#L132-L133).
3. Server dashboard includes paid/not failed orders in [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L22-L26).

**Useful probes:** React Query devtools, network panel, manual `queryClient.invalidateQueries`.

**Likely root causes:** missing dashboard invalidation after refund; unclear whether refunds should affect sales total.

**Regression test to add:** UI test or component test around invalidation behavior.

**Senior lesson:** Cache invalidation is a product contract, not just a UI detail.

## Scenario: Expired Carts Never Disappear

**Reproduction:** Create expired cart, wait for worker or invoke service in test.

**First question:** Did the service run, query find rows, or save fail?

**Narrowing path:**

1. Service registered in [Program](../../../src/NetShopifyLite.Api/Program.cs#L21-L26).
2. Timer runs hourly in [CartExpiryService.ExecuteAsync](../../../src/NetShopifyLite.Api/Services/CartExpiryService.cs#L8-L30).
3. Soft delete changes `IsDeleted` via [Entity.SoftDelete](../../../src/NetShopifyLite.Domain/Common/Entity.cs#L1-L16).
4. Query filters hide soft-deleted records in [AppDbContext.OnModelCreating](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L34-L38).

**Useful probes:** log line count, shorten timer for test, inspect database ignoring filters.

**Likely root causes:** waiting less than one hour, missing hosted service in test host, clock mismatch.

**Regression test to add:** Extract expiry logic into a service that can run once and assert soft delete.

**Senior lesson:** Background jobs need a "run once" seam for reliable tests.

## Scenario: Admin Gets 401 or 403 On Product Creation

**Reproduction:** POST `/api/v1/products` without a bearer token, or with a valid token whose role is not `Admin`.

**First question:** Is authn missing or authz failing? The status code tells you. With JWT bearer as the default scheme, a missing, expired or invalid token is challenged with **401**. A valid token that fails the `AdminOnly` role policy is forbidden with **403**. Note that the access token lives only 30 minutes and the frontend never calls `/auth/refresh`, so a "stale token" shows up as 401.

**Narrowing path:**

1. Route requires [Authorize] in [ProductsController.Create](../../../src/NetShopifyLite.Api/Controllers/ProductsController.cs#L20-L26).
2. `AdminOnly` policy is role-based in [AddInfrastructure](../../../src/NetShopifyLite.Infrastructure/DependencyInjection.cs#L41-L44).
3. JWT includes role claim in [JwtTokenService.CreateTokenPair](../../../src/NetShopifyLite.Infrastructure/Security/JwtTokenService.cs#L28-L37).
4. Client attaches token from localStorage in [api](../../../frontend/src/api.ts#L17-L31).

**Useful probes:** decode token, inspect `Authorization` header, check policy logs.

**Likely root causes:** 401 means not logged in, an expired token (30-minute lifetime in [JwtTokenService.CreateTokenPair](../../../src/NetShopifyLite.Infrastructure/Security/JwtTokenService.cs#L18-L26)) or token storage not set. 403 means the role claim is missing or not `Admin`.

**Regression test to add:** API integration tests for unauthenticated, non-admin, and admin product creation.
