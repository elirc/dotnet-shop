# System Map

## Project Graph

| Area | Project/path | Owns | Must not own |
| --- | --- | --- | --- |
| API | `src/NetShopifyLite.Api` | HTTP routes, middleware, auth attributes, hosted service registration | Business rules, SQL mapping |
| Application | `src/NetShopifyLite.Application` | Commands/queries, validation, orchestration, interfaces | ASP.NET-specific concerns |
| Domain | `src/NetShopifyLite.Domain` | Invariants, state machines, value objects | EF, HTTP, React, payment gateway details |
| Infrastructure | `src/NetShopifyLite.Infrastructure` | EF Core, PostgreSQL, JWT implementation, fake payment implementation | Controller routing or UI state |
| Frontend | `frontend` | React routes, forms, server-state cache, API calls | Domain authority or financial rules |
| Tests | `tests` | Unit and integration coverage | Product runtime behavior |

## Runtime Boundaries

- API startup composes the server in [Program](../../../src/NetShopifyLite.Api/Program.cs#L15-L111).
- Application dependencies are registered in [AddApplication](../../../src/NetShopifyLite.Application/DependencyInjection.cs#L8-L17).
- Infrastructure dependencies are registered in [AddInfrastructure](../../../src/NetShopifyLite.Infrastructure/DependencyInjection.cs#L16-L48).
- EF model ownership is centralized in [AppDbContext](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L15-L161).
- React routes live in [App](../../../frontend/src/App.tsx#L16-L38).

## Public Interfaces

| Interface | Anchor | Notes |
| --- | --- | --- |
| Products API | [ProductsController](../../../src/NetShopifyLite.Api/Controllers/ProductsController.cs#L10-L27) | Public list, admin create. |
| Orders API | [OrdersController](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L10-L29) | Admin list/refund, public checkout. |
| Auth API | [AuthController](../../../src/NetShopifyLite.Api/Controllers/AuthController.cs#L9-L68) | Login and refresh. |
| Frontend API client | [client](../../../frontend/src/api.ts#L35-L55) | Hand-written REST wrapper. |

## Synthetic Repo Adjustment

There is no real maintainer history. Modules 06 and 07 use simulated issues, PRs, and review expectations. Skip git archaeology and spend that energy on architecture critique and tests.
