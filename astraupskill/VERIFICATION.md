# Reproduction, schema upgrade and operational limits

The delivered evidence records solution restore, the complete .NET test suites against an isolated PostgreSQL server and the frontend TypeScript/Vite build. Command logs and machine-readable results are retained with the project. The provider used by handler tests is a local recording fake: no real payment, refund or email is sent. Passing test counts refer to executed tests, not the number of successful commands.

Run dotnet restore with .NET 8 first. The default integration fixture uses Testcontainers. With installed PostgreSQL binaries, use scripts/test-local.py and supply --postgres-bin and --dotnet as needed. The helper creates a unique temporary cluster, listens on loopback, passes NETSHOP_TEST_SERVER to the test process and stops the owned server afterwards. The fixture creates and drops its own randomly named database. Neither path resets the application's configured database.

Existing databases need the additive scripts/add-request-fingerprint.sql upgrade before handlers use the new column. Review and apply it to the intended database through your normal migration process. It adds a nullable column and preserves all rows. Historical null fingerprints deliberately fail automatic replay and require manual reconciliation. Fresh databases created from the EF model include the column directly. Verification does not apply this upgrade to a user's existing database.

The tests cover pure refund rejection, real persisted handler results, fake-provider call counts, matching and mismatched replay, stock preflight, restock targets and application health. They do not establish external provider exactly-once behavior, network recovery, authenticated customer ownership or complete browser end-to-end checkout. Discounted refunds are rejected until a stable net allocation ledger exists.

After a provider action succeeds, database failure can still require reconciliation. Dispose the request's context after failed persistence; tracked state is not promised to rewind automatically. Use the before snapshots and source-based exercises when reviewing future changes, and regenerate evidence after edits rather than relying on old passing results.

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)

## Recorded command evidence

The full suite passed **20 tests**. Counts refer to tests, not commands.

| Check | Exact command arguments | Exit | Evidence |
|---|---|---:|---|
| `resume14-restore-02` | `["C:\\Users\\Owner\\Desktop\\AstraOrganized2\\astra-remaining-improvements\\toolchains\\dotnet8\\dotnet.exe", "restore", "NetShopifyLite.sln", "-m:1", "-nodeReuse:false"]` | 0 | [record](evidence/resume14-restore-02.json), [log](evidence/resume14-restore-02.log) |
| `resume14-postgres-tests-03` | `["python", "scripts/test-local.py", "--dotnet", "C:/Users/Owner/Desktop/AstraOrganized2/astra-remaining-improvements/toolchains/dotnet8/dotnet.exe", "--results", "C:/Users/Owner/Desktop/AstraOrganized2/astra-remaining-improvements/checks/34d60d325094/resume14-pg03"]` | 0 | [record](evidence/resume14-postgres-tests-03.json), [log](evidence/resume14-postgres-tests-03.log) |
| `resume14-web-build-01` | `["npm.cmd", "run", "build"]` | 0 | [record](evidence/resume14-web-build-01.json), [log](evidence/resume14-web-build-01.log) |

[Machine-readable results 1](evidence/regression-1.trx), [Machine-readable results 2](evidence/regression-2.trx).
