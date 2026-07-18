# Learning Rubrics

## Observable Behaviors

| Level | You can do | Evidence |
| --- | --- | --- |
| Junior | Trace one route to one handler and make a small validation change. | You can explain [ProductsController.Create](../../../src/NetShopifyLite.Api/Controllers/ProductsController.cs#L20-L26) to [CreateProductHandler.Handle](../../../src/NetShopifyLite.Application/Catalog/CreateProduct.cs#L43-L65). |
| Mid-level | Design a cross-layer feature with tests and migration notes. | You can modify checkout/refund and name tests around [Order](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L35-L183). |
| Senior | Critique tradeoffs, reduce risk, and explain who pays for a choice. | You can defend or replace direct EF in [CheckoutHandler.Handle](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L29-L88). |

## Self-Assessment Checklist

- [ ] I can draw the API -> Application -> Domain -> Infrastructure flow without looking.
- [ ] I can identify whether a rule belongs in validator, handler, domain, or database.
- [ ] I can name one performance, security, and reliability risk with anchors.
- [ ] I can write a PR description with tests run and rollback notes.
- [ ] I can answer one comparison-card interview question with evidence.
