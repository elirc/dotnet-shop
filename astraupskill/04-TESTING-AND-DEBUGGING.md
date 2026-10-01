# Use real persistence with a recording provider

RefundPreflightTests checks pure domain behavior. A late-invalid batch must preserve all line quantities, line timestamps, order timestamp, refund collection and timeline count. Other cases reject empty, foreign, zero, negative and extreme quantities. A positive control performs a partial refund followed by the remainder and verifies that the accumulated refund amount equals the paid order total.

CommerceHandlerTests runs actual handlers with the production AppDbContext and PostgreSQL. The fixture creates unique records for every scenario. RecordingPayments counts payment and refund invocations and records the requested amount; it never contacts an external provider. Invalid batches, unsupported discounted orders and missing restock targets must leave that count at zero. Successful refund and checkout replays must keep it at one.

Replay tests change quantities, restock choice, customer, email or cart while keeping the key. Each changed request must conflict before another provider call. A legacy record with no fingerprint rejects without loading or exposing its resource. Checkout stock tests make a later cart line unavailable and verify both the tracked and persisted earlier inventory remain unchanged.

The integration fixture uses the real EF mapping rather than a portable test-only substitute. This can expose navigation-discovery, owned-value and inserted-child behavior that a repository mock would miss. The API health test also starts the application with a test connection and a non-development environment, avoiding the ordinary demo seed startup path.

These tests prove selected persistence and handler outcomes with fake provider responses. They do not prove external provider idempotency, reconciliation after network ambiguity, authenticated ownership or a browser checkout flow. Read the failed run before changing an assertion: a provider call before rejection is a production defect, while a fixture that forgot a required customer is a setup defect. Preserve a valid success case alongside negative tests.

## Source excerpt

From [tests/NetShopifyLite.UnitTests/RefundPreflightTests.cs](../tests/NetShopifyLite.UnitTests/RefundPreflightTests.cs).

```csharp
    public void Late_invalid_line_preserves_every_line_timestamp_refund_and_timeline()
    {
        var order = Paid(); var lines = order.Lines.ToArray();
        var before = lines.Select(line => (line.QuantityRefunded, line.UpdatedAt)).ToArray();
        var updated = order.UpdatedAt; var events = order.Timeline.Count;
        Assert.Throws<DomainException>(() => order.Refund(new Dictionary<Guid, int> { [lines[0].Id] = 1, [lines[1].Id] = 2 }, false, "refund"));
        Assert.Equal(before, lines.Select(line => (line.QuantityRefunded, line.UpdatedAt)).ToArray());
        Assert.Equal(updated, order.UpdatedAt); Assert.Equal(events, order.Timeline.Count); Assert.Empty(order.Refunds);
    }
```

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
