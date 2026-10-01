# From a rejected batch to an ambiguous provider outcome

Start with a paid order containing two lines: two units at ten dollars and one unit at twenty dollars. There is no discount. Request one unit from the first line and two from the second. The handler validates the request shape, rejects no duplicate IDs, and loads the order. Preflight validates the first line without mutating it, then rejects the excessive quantity on the second. The provider count remains zero, both line quantities remain zero-refunded, and no timeline event is appended.

Now request one unit from each line and choose no restock. Preflight produces a thirty-dollar plan, bounded by the remaining paid amount. The provider returns success. The domain repeats validation, applies both quantities, appends one refund and updates financial state. The handler stores the request fingerprint and saves. A replay with identical details finds that record, matches its fingerprint and returns the order without contacting the provider again.

Change only the replay's customer-independent refund quantity or restock flag. The fingerprint no longer matches, so the handler rejects before domain or provider work. For checkout, the equivalent identity check includes cart, customer and email, preventing a key alone from returning an order belonging to a different described request. This comparison is not an authentication check; the public caller's identity still needs a trusted principal in a production design.

Finally, return to the successful provider response and make SaveChanges fail. The provider may already have moved money while the database has no committed refund or replay record. Retrying blindly is unsafe unless the provider's idempotency contract and reconciliation process resolve the earlier action. Explain why a single SaveChanges call cannot roll back that external system. This trace defines the next reliability problem without pretending the current preflight change has solved distributed atomicity.

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
