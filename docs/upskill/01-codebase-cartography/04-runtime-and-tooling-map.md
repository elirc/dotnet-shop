# Runtime And Tooling Map

| Tool/runtime | Evidence | Status |
| --- | --- | --- |
| .NET 8 | API csproj targets [net8.0](../../../src/NetShopifyLite.Api/NetShopifyLite.Api.csproj#L1-L6). | SDK missing locally; commands inferred/blocked. |
| PostgreSQL/Redis/RabbitMQ | [docker-compose](../../../docker-compose.yml#L1-L30). | Docker available; compose not run. |
| Vite/React | [package.json](../../../frontend/package.json#L6-L28). | `npm run build` verified. |
| CI | [ci.yml](../../../.github/workflows/ci.yml#L1-L35). | Workflow not run locally. |
| Health checks | [Program](../../../src/NetShopifyLite.Api/Program.cs#L21-L24) and [HealthCheckTests](../../../tests/NetShopifyLite.IntegrationTests/HealthCheckTests.cs#L20-L29). | Test not run because .NET SDK missing. |

## Runtime Boundaries

- Browser: React routes and localStorage token handling.
- API process: controllers, MediatR handlers, hosted cart expiry.
- Database: PostgreSQL through EF Core.
- External side effect seam: fake payment provider.
- Queue/cache containers: present in compose but not used by product code yet.
