# Interview Prep From This Repo

Use these as mid-level interview drills. Each answer should cite real code, then generalize.

## C# / .NET Runtime

| Question | Junior answer | Mid-level adds | Senior includes |
| --- | --- | --- | --- |
| Why do handlers accept `CancellationToken`? | To cancel work. | EF async calls pass it, as in [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L27-L39). | Cancellation is a resource contract; external side effects must decide whether cancellation is safe after partial progress. |
| Why use `decimal` for money? | It is better for currency. | [Money](../../../src/NetShopifyLite.Domain/ValueObjects/Money.cs#L5-L30) stores decimal and currency together. | Also discuss rounding, currency mismatch, database precision in [OwnMoney](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L144-L150). |
| What is an async deadlock risk here? | Blocking on tasks is bad. | Code uses `await` for EF and payment calls, not `.Result`. | Watch hosted services and startup seeding; sync-over-async can starve thread pool under load. |

## ASP.NET / EF / React

| Question | Junior answer | Mid-level adds | Senior includes |
| --- | --- | --- | --- |
| Explain the request pipeline. | Program configures services and maps controllers. | [Program](../../../src/NetShopifyLite.Api/Program.cs#L55-L108) orders exception handling, logging, rate limiting, auth, authorization, health, controllers. | Ordering affects security and observability. Concrete case: `UseSerilogRequestLogging()` (line 81) is registered *outside* the correlation-id middleware (lines 82-92). The request-completed event is written after `next()` returns, when the `LogContext` property has already been disposed, so that summary line likely lacks `CorrelationId`. Moving the correlation middleware first fixes it. |
| How does EF know product SKU is unique? | It has an index. | [ConfigureCatalog](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L68-L91) maps SKU unique index. | Domain checks duplicate SKU only within a product in [Product.AddVariant](../../../src/NetShopifyLite.Domain/Catalog/CatalogModels.cs#L37-L48); global guarantee is DB-level. |
| Why use React Query? | It fetches data. | [OrdersAdmin](../../../frontend/src/App.tsx#L224-L262) uses query/mutation/invalidation. | Query keys are cache contracts; refunds may require invalidating dashboard too. |

## Debugging

| Question | Junior answer | Mid-level adds | Senior includes |
| --- | --- | --- | --- |
| Missing cart returns 500. Where do you look? | Checkout handler. | Handler throws `InvalidOperationException` at [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L37-L39); exception mapper in [Program](../../../src/NetShopifyLite.Api/Program.cs#L55-L79) lacks not-found mapping. | Define the API contract first, then add exception type, tests, and docs. |
| Dashboard is slow. What is your first measurement? | Check logs. | Time [DashboardHandler.Handle](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L22-L46) and inspect SQL. | Determine whether aggregation belongs in SQL, read model, cache, or background projection. |

## Design Tradeoffs From Comparison Cards

| Question | Junior answer | Mid-level adds | Senior includes |
| --- | --- | --- | --- |
| This repo uses controllers with MediatR. Defend it against minimal APIs. | It is organized. | [OrdersController](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L10-L29) stays thin; handlers hold use cases. | MVC ceremony is worth it while teaching boundaries; switch only if controllers add no signal. |
| Direct DbContext vs repository: which is better here? | DbContext is simpler. | [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L29-L88) exposes query shape and avoids fake repositories. | Direct EF commits application authors to EF literacy; repositories are justified when repeated query contracts or persistence migration pressure appears. |
| JWT localStorage vs cookies for admin auth? | JWT is easy. | [Login](../../../frontend/src/App.tsx#L40-L67) stores tokens; [api](../../../frontend/src/api.ts#L17-L31) sends bearer headers. | For real admin data, localStorage XSS risk likely pushes toward HTTP-only secure cookies plus CSRF strategy. |

## Behavioral Prompts

- Tell me about a time you reduced risk before implementing a feature. Use the checkout payment-before-save risk as your example.
- Tell me about a bug you found by reading rather than running. Use `CommitReserved`, a tested domain method with zero callers.
- Review this refund feature. What is blocking, important, and optional?
- You disagree with a maintainer who wants repositories everywhere. How do you argue from evidence?

**Practice format:** Answer in 90 seconds, then rewrite in 5 bullets: claim, code evidence, tradeoff, risk, test.
