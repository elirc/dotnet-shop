# Command Cheatsheet

| Command | Status | Purpose | Verification |
| --- | --- | --- | --- |
| `git rev-parse HEAD` | verified (2026-10-06) | Pin commit SHA. | `3ae906a` on `main`. It failed in the original pass, before the commit existed. See [verification log](verification-log.md). |
| `git log --oneline -30` | verified (2026-10-06) | Provenance check. | One commit: "Initial commit: netshop snapshot". |
| `git branch -r` | verified (2026-10-06) | See what else exists. | `origin/main` and `origin/gemini-copy`. The second branch has divergent code that these docs do not cover. |
| `rg --files` | verified | Inventory files. | Output recorded in log summary. |
| `dotnet --version` | not available in docs passes | Check backend SDK. | `dotnet` was not recognized in the original pass. Run it yourself. |
| `dotnet ef migrations add InitialCreate --project src/NetShopifyLite.Infrastructure --startup-project src/NetShopifyLite.Api` | inferred | Create the first migration. | Needed because the repo ships no `Migrations/` folder. Requires the `dotnet-ef` tool. The Infrastructure project already references `Microsoft.EntityFrameworkCore.Design`. |
| `docker --version` | verified | Check local Docker. | Docker 29.2.1. |
| `cd frontend; npm install` | verified | Install frontend dependencies. | Completed. |
| `cd frontend; npm run build` | verified | Typecheck and Vite production build. | Passed. |
| `cd frontend; npm audit --omit=dev` | verified | Production dependency audit. | Passed. |
| `docker compose up -d` | inferred | Start Postgres/Redis/RabbitMQ. | Compose file exists at [docker-compose](../../../docker-compose.yml#L1-L30). Only Postgres is used by code. Nothing in `src/` references Redis or RabbitMQ. |
| `dotnet test` | not run | Backend tests (5 `[Fact]`s). | The integration test needs Docker for Testcontainers. |
