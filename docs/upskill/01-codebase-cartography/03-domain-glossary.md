# Domain Glossary

| Term | Meaning here | Anchor |
| --- | --- | --- |
| Product | Sellable catalog item with variants and status. | [Product](../../../src/NetShopifyLite.Domain/Catalog/CatalogModels.cs#L13-L60) |
| Variant | SKU/barcode/price/options under a product. | [ProductVariant](../../../src/NetShopifyLite.Domain/Catalog/CatalogModels.cs#L77-L96) |
| Inventory level | Stock for one variant at one location. | [InventoryLevel](../../../src/NetShopifyLite.Domain/Inventory/InventoryModels.cs#L12-L69) |
| Cart | Temporary set of price-snapshotted lines. | [Cart](../../../src/NetShopifyLite.Domain/Sales/CartModels.cs#L6-L44) |
| Order | Financial/fulfillment aggregate and timeline. | [Order](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L35-L183) |
| Refund | Provider refund plus refund lines and optional restock. | [Refund](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L244-L267) |
| Discount code | Date/usage/min-spend constrained pricing rule. | [DiscountCode](../../../src/NetShopifyLite.Domain/Sales/DiscountCode.cs#L1-L52) |
| Idempotency record | Key/resource pair preventing duplicate checkout/refund work. | [IdempotencyRecord](../../../src/NetShopifyLite.Application/Abstractions/IdempotencyRecord.cs#L1-L10) |
