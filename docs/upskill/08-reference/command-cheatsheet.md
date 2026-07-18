# Command Cheatsheet

| Command | Status | Purpose | Verification |
| --- | --- | --- | --- |
| `git rev-parse HEAD` | verified failure | Pin commit SHA. | No commits exist; see [verification log](verification-log.md). |
| `git log --oneline -30` | verified failure | Provenance check. | Current branch has no commits. |
| `rg --files` | verified | Inventory files. | Output recorded in log summary. |
| `dotnet --version` | verified failure | Check backend SDK. | `dotnet` not recognized. |
| `docker --version` | verified | Check local Docker. | Docker 29.2.1. |
| `cd frontend; npm install` | verified | Install frontend dependencies. | Completed. |
| `cd frontend; npm run build` | verified | Typecheck and Vite production build. | Passed. |
| `cd frontend; npm audit --omit=dev` | verified | Production dependency audit. | Passed. |
| `docker compose up -d` | inferred | Start Postgres/Redis/RabbitMQ. | Compose file exists at [docker-compose](../../../docker-compose.yml#L1-L30). |
| `dotnet test` | blocked | Backend tests. | SDK missing. |
