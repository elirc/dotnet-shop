# Verification Log

> **Status note (2026-10-06), static re-check against `main` @ `3ae906a`.** The log below is the original 2026-06-10 record. It is kept as written, apart from one machine-specific path that was removed. Several of its facts have changed since then:
> - The tree is now committed. `main` is the single commit `3ae906a`, so the "no commits / untracked" results below are historical. The remote also has a `gemini-copy` branch with different handler, domain and test code. These docs do not describe it.
> - Test inventory, counted from source: 5 `[Fact]`s, 0 `[Theory]`. Unit: `InventoryTests` (2) and `OrderStateMachineTests` (2). The unit project references only `NetShopifyLite.Domain`. Integration: `HealthCheckTests` (1, Testcontainers Postgres).
> - There is no EF `Migrations/` folder, but `SeedData.SeedAsync` calls `MigrateAsync` and then queries tables. That runs in Development and therefore in `WebApplicationFactory`, whose default environment is Development. The health-check integration test may fail at startup for that reason. This is unverified because no `dotnet` command was run in this pass.
> - Link/anchor audit re-run with a Python script: every relative link resolves, every `#Lx-Ly` range is in bounds, and every anchor's first line matches the symbol it names. No backend or frontend commands were run.

## Snapshot

- Pinned SHA: unavailable at the time. `git rev-parse HEAD` failed because the current branch had no commits. It is now `3ae906a`.
- Snapshot label: uncommitted local working tree (pre-commit).
- Provenance verdict: AI-generated / synthetic.
- Documentation generated against local working tree on 2026-06-10.

## Provenance Check

Verdict: AI-generated / synthetic.

Evidence:

- `git rev-parse HEAD` failed; there is no commit SHA.
- `git log --oneline -30` failed because the current branch has no commits.
- `git status --short -- .` reported the entire project as untracked: `?? ./`.
- No `CONTRIBUTING`, `CHANGELOG`, `SECURITY`, `LICENSE`, issues, or organic commit history was found at repo root.
- Style and dependency choices are uniform across the scaffold.

Answer-key exclusion check:

- Command searched for `.seeded-flaws.md`, `ANSWER-KEY.md`, `*answer*`, and `*flaw*`.
- No matching file was found.

## Commands Run

### `git rev-parse HEAD`

Status: failed, expected for no-commit repo.

```text
HEAD
fatal: ambiguous argument 'HEAD': unknown revision or path not in the working tree.
```

### `git status --short -- .`

Status: verified.

```text
?? ./
```

### `git log --oneline -30`

Status: failed, expected for no-commit repo.

```text
fatal: your current branch 'main' does not have any commits yet
```

### `rg --files`

Status: verified. Summary: found solution, Docker/CI files, frontend app, four source projects, and two test projects.

### `dotnet --version`

Status: failed.

```text
dotnet : The term 'dotnet' is not recognized as the name of a cmdlet, function, script file, or operable program.
```

Impact: backend build/test commands are blocked locally and are labeled blocked or inferred.

### `node --version; npm --version`

Status: verified.

```text
v22.16.0
10.9.2
```

### `docker --version`

Status: verified.

```text
Docker version 29.2.1, build a5c7197
```

### `npm ci`

Status: timed out locally.

```text
command timed out after 124097 milliseconds
```

Impact: a partial install left `tsc` unavailable. `npm install` was run afterward.

### `npm install`

Status: verified.

```text
up to date, audited 77 packages in 9s
2 moderate severity vulnerabilities
```

### `npm run build`

Status: verified.

```text
> netshopifylite-frontend@0.1.0 build
> tsc -b && vite build

vite v5.4.21 building for production...
95 modules transformed.
dist/index.html                  0.40 kB
dist/assets/index-e_2VyxdA.css   2.82 kB
dist/assets/index-JSeRGn9v.js  298.33 kB
built in 27.56s
```

### `npm audit --omit=dev`

Status: verified.

```text
found 0 vulnerabilities
```

## Self Audit

### Link and line-range audit

Status: passed.

Method: inline Node script scanned all Markdown files under `docs/upskill`, resolved every relative Markdown link, and checked every `#Lx` / `#Lx-Ly` fragment against target file line counts.

Result:

```json
{
  "files": 47,
  "missing": [],
  "badLines": []
}
```

### Anchor sample audit

Status: passed.

Method: deterministic pseudo-random sample of 10 anchored links. Each target was reopened and the snippet confirmed to match the symbol or member named in the link label.

Sample checked:

| Label | Target |
| --- | --- |
| Storefront | `frontend/src/App.tsx#L69-L130` |
| ProductsController.Create | `src/NetShopifyLite.Api/Controllers/ProductsController.cs#L20-L26` |
| AddApplication | `src/NetShopifyLite.Application/DependencyInjection.cs#L8-L17` |
| Money | `src/NetShopifyLite.Domain/ValueObjects/Money.cs#L5-L30` |
| CheckoutHandler.Handle | `src/NetShopifyLite.Application/Orders/Checkout.cs#L66-L88` |
| Order.MarkPaymentSucceeded | `src/NetShopifyLite.Domain/Sales/OrderModels.cs#L89-L97` |
| AddApplication | `src/NetShopifyLite.Application/DependencyInjection.cs#L10-L15` |
| Program | `src/NetShopifyLite.Api/Program.cs#L21-L26` |
| App | `frontend/src/App.tsx#L16-L38` |
| HealthCheckTests | `tests/NetShopifyLite.IntegrationTests/HealthCheckTests.cs#L8-L47` |

## Uncertainties

- Backend compile/test correctness is unverified because `.NET` is not installed locally.
- API behavior is inferred from source reading, not exercised through running server.
- Docker Compose services were not started.
- No real OSS workflow exists; contribution and collaboration docs are simulated.

## Unfilled Stub Files

The complete tree exists, but these files still contain only skeleton TODO content. The original pass prioritized verified anchors over breadth. `05-quality-engineering/01-testing-strategy.md` was filled on 2026-10-06 and removed from this list.

- `docs/upskill/01-codebase-cartography/README.md`
- `docs/upskill/02-stack-and-language-mastery/README.md`
- `docs/upskill/02-stack-and-language-mastery/01-dotnet-runtime-model.md`
- `docs/upskill/02-stack-and-language-mastery/02-framework-mental-models.md`
- `docs/upskill/02-stack-and-language-mastery/03-type-system-and-contracts.md`
- `docs/upskill/02-stack-and-language-mastery/04-tooling-and-build-system.md`
- `docs/upskill/03-architecture-and-patterns/README.md`
- `docs/upskill/03-architecture-and-patterns/01-boundaries-and-layers.md`
- `docs/upskill/03-architecture-and-patterns/02-data-model-and-persistence.md`
- `docs/upskill/03-architecture-and-patterns/03-validation-auth-and-permissions.md`
- `docs/upskill/03-architecture-and-patterns/04-side-effects-async-and-reliability.md`
- `docs/upskill/04-code-reading-gym/README.md`
- `docs/upskill/04-code-reading-gym/02-trace-tables.md`
- `docs/upskill/04-code-reading-gym/03-fake-code-contrasts.md`
- `docs/upskill/04-code-reading-gym/04-review-katas.md`
- `docs/upskill/05-quality-engineering/README.md`
- `docs/upskill/05-quality-engineering/02-writing-tests-here.md`
- `docs/upskill/05-quality-engineering/04-performance-thinking.md`
- `docs/upskill/05-quality-engineering/05-security-checklist.md`
- `docs/upskill/05-quality-engineering/06-observability-and-operations.md`
- `docs/upskill/06-contribution-practice/README.md`
- `docs/upskill/06-contribution-practice/02-mid-level-feature-tickets.md`
- `docs/upskill/06-contribution-practice/03-senior-build-projects.md`
- `docs/upskill/06-contribution-practice/04-refactor-and-design-katas.md`
- `docs/upskill/07-career-and-collaboration/README.md`
- `docs/upskill/07-career-and-collaboration/01-code-review-mindset.md`
- `docs/upskill/07-career-and-collaboration/02-writing-prs-and-rfcs.md`
- `docs/upskill/07-career-and-collaboration/03-maintainer-communication.md`
