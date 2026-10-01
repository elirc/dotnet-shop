# Preflight is not a distributed transaction

The old refund order was dangerous: calculate a gross amount, call the provider, then let the domain discover a foreign line, excessive quantity or invalid financial state. Reversing that order makes predictable rejection safe. A pure plan also prevents a multi-line domain call from refunding its first line before failing on a later one. The plan is computed completely before the first quantity or timeline mutation.

Refund arithmetic must reflect what was paid. This delivery deliberately rejects discounted refunds because it does not yet implement a deterministic net allocation ledger. Multiplying each line's gross unit price is unsafe after an order-level discount. Supporting that feature later requires minor-unit allocation, a remainder policy and persisted line allocations that remain stable across partial refunds. A clear early rejection is the defined behavior today.

Idempotency requires identity as well as a key. A checkout key previously located a record by endpoint and key, then returned its order without comparing the new customer or cart. The fingerprint now binds those fields, normalized email and discount description, and the payment scenario. Refund fingerprints use the order, restock choice and lines sorted by line ID, so reordered equivalent requests can share identity while changed quantities cannot.

The database save still cannot atomically commit an external provider action. A successful provider response followed by a database failure can leave an unrecorded payment or refund. Concurrent first requests also need a stronger provider/database coordination design than a post-action unique replay record. The current code relies on provider idempotency behavior and does not claim exactly-once financial processing.

Likewise, a supplied customer ID is not a trusted authenticated principal. Cart-to-customer matching improves consistency but does not replace authorization. Keep identity binding, access control, database atomicity and provider recovery separate when discussing this scaffold's guarantees.


Money is immutable in the domain, but EF owned values still have one owner. Order discounts, line prices and payment/refund amounts copy incoming records with a record clone. This prevents a cart snapshot or order total from being reparented when another aggregate stores the same monetary value. The real PostgreSQL tests caught that distinction; arithmetic-only unit tests could not.

## Source excerpt

From [src/NetShopifyLite.Domain/Sales/OrderModels.cs](../src/NetShopifyLite.Domain/Sales/OrderModels.cs).

```csharp
    public Money PreflightRefund(int quantity)
    {
        if (quantity <= 0 || quantity > Quantity - QuantityRefunded) throw new DomainException("Refund quantity must be positive and no greater than the remaining quantity.");
        return UnitPrice.Multiply(quantity);
    }

    public Money Refund(int quantity)
    {
        var amount = PreflightRefund(quantity);
        QuantityRefunded += quantity;
        Touch();
        return amount;
    }
}
```

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
