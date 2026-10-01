# File Reading Order

## Junior Path

| Order | File | Look for |
| --- | --- | --- |
| 1 | [Program](../../../src/NetShopifyLite.Api/Program.cs#L15-L111) | What middleware and services exist. |
| 2 | [OrdersController](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L10-L29) | How routes delegate. |
| 3 | [CheckoutHandler](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L25-L97) | One use case end to end. |
| 4 | [Order](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L35-L183) | State transitions and invariants. |
| 5 | [App](../../../frontend/src/App.tsx#L16-L264) | Routes and async UI. |
| 6 | [api](../../../frontend/src/api.ts#L21-L55) | Request/response boundary. |

## Mid-Level Path

| Order | File | Look for |
| --- | --- | --- |
| 1 | [AppDbContext](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L15-L161) | Mapping, indexes, filters, owned types. |
| 2 | [ValidationBehavior](../../../src/NetShopifyLite.Application/Common/ValidationBehavior.cs#L6-L31) | Pipeline behavior. |
| 3 | [RefundOrderHandler](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L22-L69) | Financial side effects and idempotency. |
| 4 | [DashboardHandler](../../../src/NetShopifyLite.Application/Dashboard/GetDashboard.cs#L15-L56) | Query shape and aggregation. |
| 5 | [CartExpiryService](../../../src/NetShopifyLite.Api/Services/CartExpiryService.cs#L6-L31) | Background processing. |

## Senior Path

| Order | File | Look for |
| --- | --- | --- |
| 1 | [AddInfrastructure](../../../src/NetShopifyLite.Infrastructure/DependencyInjection.cs#L16-L48) | Lifetimes, auth, payment seam. |
| 2 | [JwtTokenService](../../../src/NetShopifyLite.Infrastructure/Security/JwtTokenService.cs#L18-L48) | Token claims and refresh-token hash. |
| 3 | [FakePaymentProvider](../../../src/NetShopifyLite.Infrastructure/Payments/FakePaymentProvider.cs#L6-L37) | External side-effect boundary. |
| 4 | [SeedData](../../../src/NetShopifyLite.Infrastructure/Persistence/SeedData.cs#L12-L51) | Demo assumptions and local credentials. |
| 5 | [HealthCheckTests](../../../tests/NetShopifyLite.IntegrationTests/HealthCheckTests.cs#L8-L47) | Integration-test infrastructure. |
