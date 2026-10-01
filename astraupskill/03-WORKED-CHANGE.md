# Build the whole refund plan before applying it

Compare Order.Refund with its original snapshot. The old loop found each line and immediately called line.Refund. If a later line was invalid, earlier quantities and timestamps had already changed. The new PreflightRefund loop resolves and validates every line, accumulates the amount and returns a read-only plan. Refund calls that method first, validates the provider identifier, and only then applies each planned quantity and appends the refund and timeline.

The handler performs the same pure preflight before the provider request. Duplicate line IDs are rejected before ToDictionary. A missing or unsafe restock target also rejects before the provider. Grouping restock quantities by variant ensures that multiple order lines referencing one variant cannot separately pass an overflow check and overflow when combined. Inventory.ValidateRestock and ValidateReservation expose non-mutating checks used during orchestration.

Checkout constructs and validates an order candidate before provider invocation. It checks every required inventory row before reserving any of them. The candidate's line rules reject invalid quantity, incomplete variant metadata and unsupported money precision. Customer existence, an owned cart's customer ID and cart expiry are also checked first. A late missing stock row therefore cannot leave an earlier tracked reservation behind.

IdempotencyRecord now has a nullable RequestFingerprint column. New commands persist it after success or a recorded payment failure. A matching replay returns the existing resource; a mismatch becomes a domain conflict. The additive SQL script adds the nullable column without deleting rows. Null fingerprints are intentionally not guessed from incomplete historical information.

Review the provider call in the excerpt. Every predictable validation and restock lookup should be above that boundary, and every accepted mutation below it. Then identify the remaining database-commit failure window, which ordering alone cannot remove.

## Source excerpt

From [src/NetShopifyLite.Application/Orders/RefundOrder.cs](../src/NetShopifyLite.Application/Orders/RefundOrder.cs).

```csharp
        var order = await LoadOrder(request.OrderId, cancellationToken);
        var quantities = request.Lines.ToDictionary(x => x.OrderLineId, x => x.Quantity);
        var plan = order.PreflightRefund(quantities);
        var restocks = new List<(InventoryLevel Inventory, int Quantity)>();
        if (request.Restock)
        {
            foreach (var group in plan.Lines.GroupBy(line => line.VariantId))
            {
                var quantity = group.Sum(line => line.Quantity);
                var inventory = await db.InventoryLevels.OrderBy(level => level.Id)
                    .FirstOrDefaultAsync(level => level.VariantId == group.Key, cancellationToken)
                    ?? throw new DomainException("Restock inventory target is missing.");
                inventory.ValidateRestock(quantity);
                restocks.Add((inventory, quantity));
            }
        }
```

## Course navigation

[README](README.md) / [01-CODEBASE-MAP](01-CODEBASE-MAP.md) / [02-CONCEPTS](02-CONCEPTS.md) / [03-WORKED-CHANGE](03-WORKED-CHANGE.md) / [04-TESTING-AND-DEBUGGING](04-TESTING-AND-DEBUGGING.md) / [05-PRACTICE](05-PRACTICE.md) / [06-SOLUTIONS-AND-REVIEW](06-SOLUTIONS-AND-REVIEW.md) / [07-TRACE-LAB](07-TRACE-LAB.md) / [VERIFICATION](VERIFICATION.md)
