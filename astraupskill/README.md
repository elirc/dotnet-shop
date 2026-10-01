# Refund preflight and request-bound replay

NetShopifyLite is a .NET 8 shop scaffold with EF Core, PostgreSQL and a React frontend. This course follows checkout and refunds across the domain, application handler, payment-provider port and database. The central improvement is rejection before an irreversible provider action: invalid refund batches and unavailable checkout inventory are validated as a whole before any payment request or aggregate mutation.

The completed implementation adds a pure refund plan, positive remaining-quantity checks, request fingerprints for idempotency records and complete inventory preflight. A matching request can replay its recorded order. A key reused with different customer, cart, email or refund details must fail. Legacy records without fingerprints require reconciliation rather than automatically returning an unrelated order. Discounted refunds are explicitly unsupported until the project has a net line-allocation ledger; rejecting them before the provider avoids refunding gross prices greater than the amount paid.

Prerequisites are basic C#, async handlers, entity tracking, relational transactions and decimal arithmetic. Money in this project uses decimal major units with two-decimal validation at the changed order boundaries. This differs from projects that represent cents as integers. A preflight computes a valid plan without mutation. Idempotency binds a retry key to an operation identity. Neither term means that a database transaction and an external provider become one atomic system.

Restore the solution with .NET 8, then run its tests using Docker or the supplied local PostgreSQL helper. The helper owns a temporary loopback cluster and the fixture owns a generated database. Tests use recording fake payments, not live charges. Read VERIFICATION and the additive fingerprint upgrade notes before applying schema changes to an existing development database.

Follow the map and worked change, attempt the exercises, and trace the provider-success/database-failure window. The course explains both the improved rejection guarantees and the operational work that remains outside this teaching scaffold.

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
