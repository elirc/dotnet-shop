# Compare outcomes rather than merely exceptions

For the reordered refund exercise, sorting line IDs before serialization produces one canonical request description. Restock remains part of that description, so changing it is a different operation. A correct replay test checks the returned order identity, provider invocation count, refund collection and quantities. It must not simply assert that a second call did not throw; an implementation could accidentally perform the refund twice and still return success.

For the shared-variant exercise, group the plan lines by VariantId and sum their quantities before resolving the restock row. Validate the aggregate against both OnHand and Available using subtraction from the integer maximum. This makes overflow rejection happen before provider invocation. The domain Restock method repeats its guard because other callers may bypass the handler. Both layers protect a distinct entry point.

For a declined checkout, the candidate order exists only in memory until the save. The handler makes no reservation until the provider returns success. On decline it records payment failure and the matching replay fingerprint, then persists the order. Replaying the same key and request should return that resource even if the cart subsequently changes; a new operation requires deliberate new identity and cannot borrow the old result.

For discounted refunds, persist the allocation used when charging rather than recomputing from mutable product prices. Allocate residual cents deterministically and track previously refunded allocated amounts. Partial quantity allocation needs a stable per-unit or cumulative policy so repeated partial refunds converge exactly to the original net amount. Historical orders without that ledger require an explicit migration or reconciliation policy. The delivered implementation currently rejects them before the provider.

A final review should inspect the external side-effect boundary. Passing these tests does not eliminate a successful provider action followed by failed database commit. A durable operation state machine, provider reconciliation and trusted customer authorization remain distinct future work. State those limits without weakening the implemented preflight and replay guarantees.

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
