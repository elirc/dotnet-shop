# Runtime And Tooling Map

| Tool/runtime | Evidence | Status |
| --- | --- | --- |
| .NET 8 | All six csproj files target [net8.0](../../../src/NetShopifyLite.Api/NetShopifyLite.Api.csproj#L1-L6). | No docs pass has run `dotnet`, so backend commands are inferred. |
| EF Core migrations | [SeedData](../../../src/NetShopifyLite.Infrastructure/Persistence/SeedData.cs#L14-L19) calls `MigrateAsync`. | There is no `Migrations/` folder in the repo, so you must add one before the first run. |
| PostgreSQL/Redis/RabbitMQ | [docker-compose](../../../docker-compose.yml#L1-L30). | Compose not run. Only Postgres is referenced by code. |
| Vite/React | [package.json](../../../frontend/package.json#L6-L28). | `npm run build` verified. |
| CI | [ci.yml](../../../.github/workflows/ci.yml#L1-L35). | Workflow not run locally. |
| Health checks | [Program](../../../src/NetShopifyLite.Api/Program.cs#L21-L24) and [HealthCheckTests](../../../tests/NetShopifyLite.IntegrationTests/HealthCheckTests.cs#L20-L29). | Not run. It boots the app in Development, which runs seeding, so it hits the missing-migrations problem above. |

## Runtime Boundaries

- Browser: React routes and localStorage token handling.
- API process: controllers, MediatR handlers, hosted cart expiry.
- Database: PostgreSQL through EF Core.
- External side effect seam: fake payment provider.
- Queue/cache containers: present in compose but not used by product code yet.
