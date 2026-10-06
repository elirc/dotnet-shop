# NetShopifyLite Training Lab

This curriculum turns NetShopifyLite into a training lab for a junior engineer growing toward mid-level and senior judgment. The repo is a synthetic ecommerce scaffold, not an organically grown OSS project: `main` is a single snapshot commit (`3ae906a`, "Initial commit: netshop snapshot"), there is no CONTRIBUTING/CHANGELOG or issue history, and the style is very uniform. Treat the contribution modules as simulated maintainer practice.

> **Status note (2026-10-06).** These docs describe `main`. The remote also has a `gemini-copy` branch that changes `Checkout.cs`, `RefundOrder.cs`, `OrderModels.cs`, `InventoryModels.cs` and `AppDbContext.cs` and adds tests and an `astraupskill/` folder. None of that is on `main`, and none of the anchors below point at it. 28 of the 47 files in this tree are still one-line `TODO` stubs; the list is in [verification log](08-reference/verification-log.md#unfilled-stub-files). The files with real content are the ones linked from the tracks below.

NetShopifyLite is a .NET 8 Web API plus React/Vite admin/storefront. The server wires middleware, API versioning, health checks, rate limiting, auth, telemetry, and controllers in [Program](../../src/NetShopifyLite.Api/Program.cs#L15-L111). Application use cases use MediatR and FluentValidation through [AddApplication](../../src/NetShopifyLite.Application/DependencyInjection.cs#L8-L17). Domain rules sit in entities such as [Order](../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L35-L183) and [InventoryLevel](../../src/NetShopifyLite.Domain/Inventory/InventoryModels.cs#L12-L69). Persistence is EF Core code-first in [AppDbContext](../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L15-L161). The client uses React Query, zod, and route pages in [App](../../frontend/src/App.tsx#L16-L264).

The senior-mindset line: a junior asks "how do I make it work?", a mid-level engineer asks "is this the right pattern?", and a senior asks "what does this commit us to, who pays, and how do we reduce risk?"

## How To Use This

| Track | Path | Outcome |
| --- | --- | --- |
| Weekend | Start with [00-fast-track](00-fast-track.md), then one checkout flow in [key flows](01-codebase-cartography/05-key-flows.md), then one comparison card in [comparative implementations](03-architecture-and-patterns/07-comparative-implementations.md). | You can run the frontend build, explain one flow, and name one risk. |
| Two weeks | Add [file reading order](01-codebase-cartography/02-file-reading-order.md), [pattern catalog](03-architecture-and-patterns/05-pattern-catalog.md), [annotation drills](04-code-reading-gym/01-annotation-drills.md), and [debugging](05-quality-engineering/03-systematic-debugging.md). | You can make small changes and write useful tests. |
| Eight weeks | Work through architecture, quality, contribution tickets, and interview prep. | You can design cross-layer changes and review tradeoffs. |
| Ongoing | Keep [risk register](08-reference/risk-register.md) and [learning rubrics](08-reference/learning-rubrics.md) open during feature work. | You practice senior review habits. |

## Learner Profiles

| Learner | Recommended path |
| --- | --- |
| Brand-new junior | Read the fast track, then annotate [CheckoutHandler.Handle](../../src/NetShopifyLite.Application/Orders/Checkout.cs#L27-L90). Ignore architecture critique until you can trace data shapes. |
| Junior with stack familiarity | Start at [system map](01-codebase-cartography/01-system-map.md), then do two good-first tickets. Focus on validation, DTOs, and tests. |
| Mid-level new to repo | Read [key flows](01-codebase-cartography/05-key-flows.md), [comparisons](03-architecture-and-patterns/07-comparative-implementations.md), and [debugging](05-quality-engineering/03-systematic-debugging.md). Produce a small RFC before coding. |
| Senior doing architecture review | Start with [architecture critique](03-architecture-and-patterns/06-architecture-critique.md), [risk register](08-reference/risk-register.md), and [comparisons](03-architecture-and-patterns/07-comparative-implementations.md). Treat claims as hypotheses unless anchored. |

## Conventions

- Anchors use `SymbolName(path#Lx-Ly)`. All anchors refer to `main` at `3ae906a`. They were written against the pre-commit working tree. On 2026-10-06 every anchor was re-checked against `3ae906a`: each file exists, each line range is in bounds, and each range starts at the symbol it names.
- Code labeled `Illustrative: not from this repo` is invented for comparison or exercises.
- Commands are either **verified** with output in the verification log or **inferred**.
- Because this repo is synthetic, modules 06 and 07 simulate OSS contribution. The learner role-plays contributor; the docs role-play maintainer expectations.
- Self-grading rubrics use Basic, Solid, Strong. Strong means you can explain failure modes, not just produce the answer.
