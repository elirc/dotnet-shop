# Trace the handler, aggregate and persistence model

CheckoutCommand and RefundOrderCommand live in src/NetShopifyLite.Application/Orders. Their handlers invoke validators directly before reading replay records, so future internal callers do not depend on an HTTP validation pipeline having run. RequestIdentity serializes a normalized request description and hashes it. IdempotencyRecord stores that fingerprint alongside key, endpoint and resource ID.

RefundOrderHandler loads the order with lines, payments, refunds and timeline. It rejects duplicate line IDs before building a dictionary, then asks Order.PreflightRefund to validate the entire batch and calculate its total. If restocking is requested, it resolves every inventory target and validates each aggregate quantity before contacting the provider. Only after a successful provider result does it apply the domain refund, restock and save the replay record.

Order and OrderLine are in Domain/Sales/OrderModels.cs. OrderLine.PreflightRefund validates a positive quantity against the remaining quantity using subtraction, avoiding overflow from addition. Order.PreflightRefund checks financial state, supported pricing policy, every requested line and the remaining paid amount. Order.Refund repeats that pure validation before changing any line, creating history or touching timestamps.

CheckoutHandler loads the cart and customer, checks cart ownership and expiry, prices an order candidate and resolves all inventory reservations. A successful payment result is followed by reservation and order payment state changes. A declined result records a failed order without first mutating and undoing inventory. AppDbContext persists the complete graph and the idempotency record.

The EF mapping uses public collection navigations with backing-field access and declares domain-generated GUIDs. This avoids duplicate navigation discovery and mistaken updates of newly appended child records. Tests exercise the production model with PostgreSQL, while the provider remains a controlled fake that counts actual handler invocations.

## Source excerpt

From [src/NetShopifyLite.Application/Abstractions/RequestIdentity.cs](../src/NetShopifyLite.Application/Abstractions/RequestIdentity.cs).

```csharp
public static class RequestIdentity
{
    public static string Fingerprint<T>(T request) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));

    public static void RequireMatch(IdempotencyRecord existing, string fingerprint)
    {
        if (existing.RequestFingerprint is null)
            throw new DomainException("Legacy idempotency record has no request identity; manual reconciliation is required before replay.");
        if (!string.Equals(existing.RequestFingerprint, fingerprint, StringComparison.Ordinal))
            throw new DomainException("This idempotency key was already used for a different request.");
    }
}
```

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
