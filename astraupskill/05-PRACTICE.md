# Practice replay identity and failure ordering

Exercise one: create a refund request with two valid line IDs in one order, then replay it with those lines reversed. Both requests should produce the same fingerprint because the handler sorts line identities before hashing. Assert a single provider call and a single persisted refund. Then change only one quantity and prove that the same key conflicts before another provider call.

Exercise two: extend the restock test with two order lines sharing one variant. Put that inventory row near the maximum supported integer value. Choose quantities that would pass separately but overflow in combination. The handler must group and validate the total before the provider. Explain why testing only one line would miss this orchestration defect even if Inventory.ValidateRestock itself were correct.

Exercise three: add a declined checkout case. Begin with sufficient inventory and a valid customer/cart. Configure the recording provider to decline. Verify the returned order is payment-failed, no reservation was made, and a replay with the same identity returns that recorded outcome without a second provider invocation. Distinguish a declined response from an exception or unknown network outcome.

Exercise four is a future design: support discounted refunds with a net allocation ledger. Define a two-decimal minor-unit conversion, deterministic remainder allocation, persistence of each line's paid allocation and a rule for successive partial quantities. Show that cumulative refunds cannot exceed paid totals regardless of line order. Include migration handling for historical discounted orders before enabling the provider path.

For each implemented exercise, identify the earliest rejection boundary and the complete set of state that must remain unchanged. Use fixture-owned databases only. Record test outcomes with their exact command, and label the discounted-refund design as a proposal until both the domain ledger and provider orchestration are implemented and tested.

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
