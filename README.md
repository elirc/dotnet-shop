# NetShopifyLite

NetShopifyLite is a .NET 8 + React ecommerce admin and lightweight storefront scaffold. It follows a layered architecture:

`API -> Application -> Domain -> Infrastructure`

## Stack

- .NET 8 Web API, EF Core, PostgreSQL
- MediatR, FluentValidation, Serilog, OpenTelemetry
- JWT bearer auth with refresh-token model
- React + TypeScript + Vite
- TanStack Query, react-hook-form, zod
- Docker Compose for PostgreSQL, Redis, and RabbitMQ

## Run Locally

Prerequisites:

- .NET 8 SDK
- Node 22+
- Docker Desktop

```powershell
docker compose up -d
dotnet restore
dotnet ef database update --project src/NetShopifyLite.Infrastructure --startup-project src/NetShopifyLite.Api
dotnet run --project src/NetShopifyLite.Api
```

In another terminal:

```powershell
cd frontend
npm install
npm run dev
```

API:

- Swagger: `http://localhost:5000/swagger`
- Health: `http://localhost:5000/healthz`
- API root: `http://localhost:5000/api/v1`

Frontend:

- Vite dev server: `http://localhost:5173`

## Seed Data

The API seeds a demo catalog, inventory locations, customers, and orders in development through `SeedData`.

Demo admin:

- Email: `admin@netshop.local`
- Password: `Passw0rd!`

## Project Notes

- Money is represented by `Money` with decimal amount and ISO currency.
- Checkout and refund endpoints accept idempotency keys.
- Order transitions are enforced in the domain aggregate.
- All financial mutations append an order timeline event.
- Payment behavior is abstracted behind `IPaymentProvider`; the fake provider supports success, failure, and delay test scenarios.
- List endpoints use `page`, `pageSize`, `sort`, and filter query parameters.

## Tests

```powershell
dotnet test
```

The test projects include:

- Domain/application unit tests with xUnit
- API integration-test skeleton using Testcontainers for PostgreSQL

## CI

GitHub Actions workflow is in `.github/workflows/ci.yml` and runs backend restore/build/test plus frontend install/typecheck/build.

## Refund and checkout learning course

[Start the source-based course](astraupskill/README.md) for batch preflight, request-bound idempotency and provider recovery limits. Existing databases require the additive [fingerprint column upgrade](scripts/add-request-fingerprint.sql); historical records without fingerprints fail automatic replay and require reconciliation. Discounted refunds are safely rejected until a net allocation ledger is implemented.

After `dotnet restore`, local PostgreSQL binaries can run the complete suite with `python scripts/test-local.py --postgres-bin "C:/Program Files/PostgreSQL/18/bin" --dotnet dotnet`; the helper owns a disposable database cluster.
