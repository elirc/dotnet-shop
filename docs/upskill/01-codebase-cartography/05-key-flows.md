# Key Flows

Verification notes: each claim below is anchored to files opened during documentation. Commands were not used to exercise the API because the .NET SDK is not installed locally.

## Flow: Storefront Checkout

**Why it matters:** Checkout crosses every important boundary: React state, API routing, validation, inventory, payment, order state, and EF persistence. It is the best single flow for learning blast radius.

**Open first:** [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L27-L90) because it is the orchestration point.

| Step | Owner | File | What happens | Data shape | Risk |
| --- | --- | --- | --- | --- | --- |
| 1 | UI | [Storefront](../../../frontend/src/App.tsx#L69-L130) | Keeps cart/order state and submits checkout mutation. | `cartId`, random `customerId`, email, discount code, idempotency key | Client creates customer id; possible fake identity model. |
| 2 | Client API | [client.checkout](../../../frontend/src/api.ts#L47-L47) | POSTs JSON to `/api/v1/orders/checkout`. | unknown body typed only at callsite | No shared generated API contract. |
| 3 | Controller | [OrdersController.Checkout](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L20-L21) | Sends command to MediatR. | `CheckoutCommand` | Endpoint is public; no rate or abuse-specific policy beyond global limiter. |
| 4 | Validation | [CheckoutValidator](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L14-L23) | Requires cart/customer/email/idempotency key. | command fields | Does not validate discount length or payment scenario. |
| 5 | Application | [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L29-L64) | Checks idempotency, loads cart, prices subtotal, reserves inventory. | cart lines -> money subtotal | Per-line inventory query can become N+1. |
| 6 | Domain/payment | [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L66-L88) | Creates order, calls payment, records idempotency, saves. | `Order` aggregate | A single `SaveChangesAsync` writes inventory, order and idempotency rows in one DB transaction. The payment call happens *before* that save, so a crash or a save failure leaves a charged payment with no order. On success, reserved stock is never committed: `CommitReserved` has no callers. |
| 7 | Domain | [Order.MarkPaymentSucceeded](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L89-L97) | Moves pending to paid and writes timeline. | order state/timeline | Domain prevents wrong transition but not persistence race by itself. |

**Validation & authorization:** [CheckoutValidator](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L14-L23); endpoint is public in [OrdersController](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L20-L21).

**Persistence & side effects:** EF sets are exposed through [IAppDbContext](../../../src/NetShopifyLite.Application/Abstractions/IAppDbContext.cs#L9-L23); fake payment behavior is in [FakePaymentProvider](../../../src/NetShopifyLite.Infrastructure/Payments/FakePaymentProvider.cs#L6-L37).

**Tests:** No direct checkout integration test found. Existing domain coverage exercises refund and invalid fulfillment in [OrderStateMachineTests](../../../tests/NetShopifyLite.UnitTests/OrderStateMachineTests.cs#L8-L45).

**Juniors miss:** the save at the end makes the *database* writes atomic. It cannot roll back the external payment that already happened. Also, the cart is never marked consumed. [Storefront](../../../frontend/src/App.tsx#L83-L95) keeps `cart` in state and sends a fresh `crypto.randomUUID()` idempotency key on every click, so pressing Checkout twice creates two orders from the same cart.

**Seniors notice:** idempotency is enforced by a lookup plus a unique `(Key, Endpoint)` index ([ConfigureSales](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L141-L141)). Every entity also has an `xmin` row version ([OnModelCreating](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L34-L38)). Two concurrent requests therefore fail at save with an EF exception rather than double-writing, but that exception falls into the `_ => 500` arm of the [exception handler](../../../src/NetShopifyLite.Api/Program.cs#L60-L66). There is no outbox or reconciliation for the payment boundary.

**Drill:** Draw a trace table with columns `cart line`, `inventory before`, `inventory after reserve`, `payment result`, `order status`.

**Check:** use the seeded cart from [SeedData](../../../src/NetShopifyLite.Infrastructure/Persistence/SeedData.cs#L31-L48): 2 x tee at 24.00 and 1 x mug at 14.00, with `WELCOME10`, whose minimum spend is 20. Your table should end with subtotal 62.00, discount 6.20 and total 55.80. On the success path, tee should go `Available` 20→18 / `Reserved` 0→2 and mug 3→2 / 0→1, with `OnHand` unchanged at 20 and 3. On the failure path, use an idempotency key containing `fail` ([FakePaymentProvider](../../../src/NetShopifyLite.Infrastructure/Payments/FakePaymentProvider.cs#L15-L18)). `Reserved` should return to 0, and status should be `PaymentFailed` / financial `Failed`.

**Self-grade:** Basic: you can list steps. Solid: you can identify the N+1 and transaction questions. Strong: you can propose a test that proves failed payment releases inventory.

## Flow: Admin Product Creation

**Why it matters:** It shows the clean architecture happy path: controller -> command -> validation -> domain entity -> EF save.

**Open first:** [CreateProductHandler.Handle](../../../src/NetShopifyLite.Application/Catalog/CreateProduct.cs#L43-L65).

| Step | Owner | File | What happens | Data shape | Risk |
| --- | --- | --- | --- | --- | --- |
| 1 | UI | [ProductsAdmin](../../../frontend/src/App.tsx#L170-L208) | zod validates form and sends product body. | title, slug, sku, price | UI schema is separate from backend validator. |
| 2 | API client | [client.createProduct](../../../frontend/src/api.ts#L43-L43) | POSTs to `/products` with bearer token if present. | unknown body | Contract drift possible. |
| 3 | Controller | [ProductsController.Create](../../../src/NetShopifyLite.Api/Controllers/ProductsController.cs#L20-L26) | Requires `AdminOnly`, sends command. | `CreateProductCommand` | Role-only authorization; no resource scoping. |
| 4 | Validation | [CreateProductValidator](../../../src/NetShopifyLite.Application/Catalog/CreateProduct.cs#L25-L39) | Checks title, slug, variants, sku, price, currency. | command | Does not validate option value shape deeply. |
| 5 | Domain | [Product.AddVariant](../../../src/NetShopifyLite.Domain/Catalog/CatalogModels.cs#L37-L48) | Prevents duplicate SKU within product and adds variant. | product aggregate | Global SKU uniqueness is enforced in DB mapping, not domain. |
| 6 | Persistence | [ConfigureCatalog](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L54-L92) | Maps slug/SKU indexes and owned money. | EF entity graph | Option values stored as JSON string, harder to query. |

**Tests:** No direct product creation tests found.

**Drill:** Add a failing test for duplicate slug at handler level. Decide whether it should assert `InvalidOperationException` or a domain/application-specific exception.

## Flow: Admin Refund

**Why it matters:** Refunds are financial mutations; they must be idempotent, authorized, stateful, and auditable.

**Open first:** [RefundOrderHandler.Handle](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L24-L59).

| Step | Owner | File | What happens | Data shape | Risk |
| --- | --- | --- | --- | --- | --- |
| 1 | UI | [OrdersAdmin](../../../frontend/src/App.tsx#L224-L262) | Renders orders and triggers refund of quantity 1. | order id, line id | No confirmation or amount preview. |
| 2 | Client | [client.refund](../../../frontend/src/api.ts#L49-L53) | Sends idempotency key, restock flag, line quantity. | refund request | Client chooses restock. |
| 3 | Controller | [OrdersController.Refund](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L23-L28) | Requires AdminOnly and sends command. | `RefundOrderCommand` | Role-only auth; no per-order authorization. |
| 4 | Application | [RefundOrderHandler.Handle](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L26-L45) | Checks idempotency, loads order, computes amount, calls provider. | line quantities -> money | `Single` throws if line id invalid; error envelope becomes 500 unless handled. |
| 5 | Domain | [Order.Refund](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L128-L148) | Enforces paid/partially refunded status and records timeline. | refund aggregate | Domain allows refund of unfulfilled paid lines, which may be OK but must be explicit. |
| 6 | Inventory | [RefundOrderHandler.Handle](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L47-L55) | Optionally restocks inventory. | inventory adjustment | Restock is best-effort nullable lookup. |

**Tests:** [Paid_order_can_be_partially_refunded_and_records_timeline](../../../tests/NetShopifyLite.UnitTests/OrderStateMachineTests.cs#L10-L28) covers domain state, not API auth or inventory restock.

**Drill:** Write a missing test for invalid refund line id. Decide expected problem status before writing implementation.

## Flow: Cart Expiry Background Job

**Why it matters:** Background work changes data without a user request. That changes observability, scoping, cancellation, and failure thinking.

**Open first:** [CartExpiryService.ExecuteAsync](../../../src/NetShopifyLite.Api/Services/CartExpiryService.cs#L8-L30).

| Step | Owner | File | What happens | Data shape | Risk |
| --- | --- | --- | --- | --- | --- |
| 1 | Startup | [Program](../../../src/NetShopifyLite.Api/Program.cs#L21-L26) | Registers application, infrastructure, health checks, hosted service. | DI graph | Hosted service shares API process lifecycle. |
| 2 | Worker | [CartExpiryService](../../../src/NetShopifyLite.Api/Services/CartExpiryService.cs#L10-L17) | Every hour creates scope and queries expired carts. | carts by `ExpiresAt` | No batch limit; many expired carts can create a large transaction. |
| 3 | Domain/common | [Entity.SoftDelete](../../../src/NetShopifyLite.Domain/Common/Entity.cs#L1-L16) | Marks each cart deleted. | `IsDeleted` | Soft delete hides records through query filters. |
| 4 | Persistence | [CreateSoftDeleteFilter](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L34-L52) | Applies global filter to entity types. | EF model | Filters can surprise admin/reporting queries. |

**Tests:** No direct background-service test found.

**Drill:** Propose a batching strategy and one metric that would tell you expiry is failing.

## Flow: Admin Dashboard Query

**Why it matters:** Dashboards are read-heavy, easy to make slow, and often hide N+1 or unbounded data scans.

**Open first:** [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L17-L55).

| Step | Owner | File | What happens | Data shape | Risk |
| --- | --- | --- | --- | --- | --- |
| 1 | UI | [Dashboard](../../../frontend/src/App.tsx#L132-L156) | Fetches dashboard and renders metrics. | dashboard DTO | No date range control yet. |
| 2 | Controller | [DashboardController.Get](../../../src/NetShopifyLite.Api/Controllers/DashboardController.cs#L1-L20) | Defaults date range and sends query. | from/to | Admin-only role policy. |
| 3 | Application | [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L22-L46) | Loads orders with lines into memory, groups sales/status/products. | orders and lines | Could become expensive for long ranges. |
| 4 | Persistence | [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L48-L52) | Joins low-stock levels to variants. | low stock DTO | Missing explicit order on `Take(20)`. |

**Drill:** Rewrite top-products aggregation as an IQueryable projection on paper. Explain what moves from CLR memory to SQL.
