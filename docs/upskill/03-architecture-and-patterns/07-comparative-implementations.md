# Comparative Implementations

Senior engineers rarely choose between "good" and "bad." They choose between viable designs and understand who pays for each choice.

## Comparison 1: Controllers With MediatR vs Minimal APIs

**The decision this repo made:** Controllers bind routes and delegate to MediatR handlers, as in [OrdersController](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L10-L29).

**The alternative:** Minimal APIs colocate route declarations and handler invocation.

```csharp
// Illustrative: not from this repo.
app.MapPost("/api/v1/orders/checkout", async (CheckoutCommand command, IMediator mediator) =>
    Results.Ok(await mediator.Send(command)));
```

| Dimension | This repo's choice | Alternative |
| --- | --- | --- |
| Complexity / ceremony | More files and attributes; familiar MVC conventions. | Less ceremony; can become crowded in `Program.cs`. |
| Testability | Controller tests are possible, but most value is handler tests. | Endpoint tests through WebApplicationFactory remain similar. |
| Performance characteristics | MVC overhead is usually negligible for this app. | Slightly leaner pipeline, not the main bottleneck. |
| Coupling & blast radius | Route changes live in controllers; use cases stay in application. | Route and binding choices may live near startup. |
| Failure modes unique to it | Attributes can obscure policy drift. | Inline lambdas can accumulate business logic. |
| Migration cost in this repo | Medium: five controllers and Swagger/versioning conventions. | Medium: rewrite route mapping and preserve versioning/auth. |

**What each choice commits you to / who pays:** Controllers commit maintainers to MVC conventions; minimal APIs commit maintainers to stricter discipline around not stuffing logic into route lambdas.

**Verdict for this repo:** Right call for training. Controllers make boundaries visible.

**Switch signal:** Revisit if endpoints stay small, controller classes add no value, and team wants lower ceremony.

**Drill:** Implement `GET /products` both ways in a scratch branch and compare where auth, versioning, and OpenAPI metadata live.

## Comparison 2: Direct DbContext In Handlers vs Repository Layer

**The decision this repo made:** Handlers depend on `IAppDbContext` and query EF directly, as in [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L29-L88).

**The alternative:** Repository interfaces hide EF queries behind domain-specific methods.

```csharp
// Illustrative: not from this repo.
public interface IOrderRepository
{
    Task<Cart> GetCartForCheckout(Guid cartId, CancellationToken ct);
    Task AddOrder(Order order, CancellationToken ct);
}
```

| Dimension | This repo's choice | Alternative |
| --- | --- | --- |
| Complexity / ceremony | Low ceremony; EF capabilities visible. | More interfaces and implementations. |
| Testability | Handler tests need EF test double or real provider. | Repositories can be mocked, but mocks may lie about query behavior. |
| Performance characteristics | Query shape is visible; easier to spot `Include` and N+1. | Query performance can be hidden behind abstractions. |
| Coupling & blast radius | Application knows EF concepts like `Include`, `AsNoTracking`. | Application couples to repository contract instead. |
| Failure modes unique to it | Handlers can accumulate persistence details. | Generic repositories often erase useful query semantics. |
| Migration cost in this repo | Low to medium: introduce repositories around checkout/refund first. | Ongoing cost: every new use case needs repository API design. |

**What each choice commits you to / who pays:** Direct DbContext commits application authors to EF literacy. Repository commits maintainers to a second abstraction that must remain honest.

**Verdict for this repo:** Defensible. It is small enough that direct EF is clearer.

**Switch signal:** Revisit when repeated query shapes appear across handlers or persistence changes are planned.

**Migration drill:** Move checkout to repositories. Plan: define `ICartCheckoutReader`, `IInventoryWriter`, and `IOrderWriter`; add integration tests around current checkout behavior; replace only `CheckoutHandler`; keep old direct queries until tests pass; rollback by reverting registrations. Self-grade: Basic names interfaces; Solid preserves transaction and idempotency tests; Strong proves generated SQL or integration behavior did not regress.

## Comparison 3: JWT In Local Storage vs Cookie-Based Session

**The decision this repo made:** The frontend stores access/refresh tokens in `localStorage` in [Login](../../../frontend/src/App.tsx#L40-L67), and the API client reads the bearer token in [api](../../../frontend/src/api.ts#L17-L31).

**The alternative:** HTTP-only secure cookies with CSRF protection.

```typescript
// Illustrative: not from this repo.
await fetch("/api/v1/auth/login", { method: "POST", credentials: "include", body });
```

| Dimension | This repo's choice | Alternative |
| --- | --- | --- |
| Complexity / ceremony | Simple demo flow. | Requires cookie flags, CSRF, same-site decisions. |
| Testability | Easy to stub localStorage. | Browser/integration tests must handle cookies. |
| Performance characteristics | No meaningful difference. | No meaningful difference. |
| Coupling & blast radius | Client owns token storage and headers. | Server owns session transport; client uses credentials. |
| Failure modes unique to it | XSS can read tokens. | CSRF if cookie policy is wrong. |
| Migration cost in this repo | Medium: auth controller, client API, CORS/CSRF, tests. | N/A |

**What each choice commits you to / who pays:** JWT/localStorage makes the frontend pay token-security costs. Cookies make the backend pay CSRF and deployment-origin costs.

**Verdict for this repo:** Acceptable for training, questionable for production admin.

**Switch signal:** Switch before handling real admin data, PII, or payment operations.

**Drill:** Write a one-page RFC for cookie auth. Include CSRF, refresh, logout, and local dev implications.

## Comparison 4: React Query vs Hand-Rolled Fetch State

**The decision this repo made:** Components use React Query for reads and mutations, such as [Dashboard](../../../frontend/src/App.tsx#L132-L156) and [OrdersAdmin](../../../frontend/src/App.tsx#L224-L262).

**The alternative:** Local `useEffect`, `useState`, and manual loading/error handling.

```typescript
// Illustrative: not from this repo.
useEffect(() => {
  setLoading(true);
  fetch("/api/v1/orders").then(r => r.json()).then(setOrders).finally(() => setLoading(false));
}, []);
```

| Dimension | This repo's choice | Alternative |
| --- | --- | --- |
| Complexity / ceremony | Requires query keys and provider setup. | Looks simple at first. |
| Testability | Can test query states with provider harness. | Component tests must control every state transition. |
| Performance characteristics | Built-in caching and dedupe. | Easy to duplicate requests. |
| Coupling & blast radius | Query keys become contracts. | Fetch logic spreads across components. |
| Failure modes unique to it | Missing invalidation gives stale UI. | Race conditions and stale closures. |
| Migration cost in this repo | Low: few query calls. | N/A |

**Verdict for this repo:** Right call. Even the small admin UI benefits from consistent server-state semantics.

**Switch signal:** Do not switch away; instead add typed API generation if contract drift becomes painful.

**Drill:** After `client.refund`, decide whether to invalidate `orders`, `dashboard`, and `products`. Defend your answer.
