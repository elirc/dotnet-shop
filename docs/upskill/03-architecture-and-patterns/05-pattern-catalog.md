# Pattern Catalog

## Pattern: Controller As Transport Adapter

**Problem:** HTTP concerns should not own business rules.

**General shape:** Controller binds request, enforces route-level authorization, delegates to application handler.

**Real example:** [OrdersController](../../../src/NetShopifyLite.Api/Controllers/OrdersController.cs#L10-L29)

**Second:** [ProductsController.Create](../../../src/NetShopifyLite.Api/Controllers/ProductsController.cs#L20-L26)

**Why it works:** It keeps HTTP route shape separate from checkout/refund/product creation decisions.

**Failure modes:** Controllers can become policy dumps; route-level auth can hide missing resource checks.

**Use when:** A route maps cleanly to one command/query.

**Avoid when:** The endpoint is a streaming protocol, webhook, or very small service where minimal APIs reduce ceremony.

**Drill:** Mark every line in `OrdersController` as transport, authorization, or delegation. If any line is business logic, propose where it belongs.

## Pattern: MediatR Command Handler

**Problem:** Use cases need a home that is not controller or entity.

**General shape:** A record request plus validator plus handler.

**Real example:** [CheckoutCommand and CheckoutHandler](../../../src/NetShopifyLite.Application/Orders/Checkout.cs#L11-L97)

**Second:** [CreateProductCommand and Handler](../../../src/NetShopifyLite.Application/Catalog/CreateProduct.cs#L10-L66)

**Why it works:** The handler can coordinate DbContext, payment provider, and domain aggregate while remaining testable.

**Failure modes:** Handlers can become transaction scripts that bypass domain invariants; too many tiny commands add ceremony.

**Use when:** The operation crosses boundaries or needs validation/pipeline behaviors.

**Avoid when:** A query is trivial and the team values minimal indirection.

**Drill:** Identify which lines in `CheckoutHandler` are orchestration and which are domain decisions. Move one domain decision into an entity on paper.

## Pattern: Validation Pipeline

**Problem:** Every request should pass consistent validation before a handler runs.

**General shape:** Register validators and a MediatR pipeline behavior.

**Real example:** [ValidationBehavior.Handle](../../../src/NetShopifyLite.Application/Common/ValidationBehavior.cs#L10-L30)

**Second:** [AddApplication](../../../src/NetShopifyLite.Application/DependencyInjection.cs#L10-L15)

**Why it works:** Validators stay close to command shape and are applied uniformly.

**Failure modes:** The behavior calls the synchronous `v.Validate(context)`. If someone later adds an async rule (`MustAsync`), FluentValidation 11 throws `AsyncValidatorInvokedSynchronouslyException` at runtime, and that becomes a 500 instead of a 400. Switch to `ValidateAsync` before adding such a rule. Validation can also drift from the frontend zod schemas.

**Use when:** Most use cases are MediatR requests.

**Avoid when:** The app uses minimal APIs with endpoint filters as the dominant pattern.

**Drill:** Add a validator rule for `RefundOrderCommand` that line ids must be non-empty. Then ask: is this validation or domain invariant?

**Check:** your rule goes inside the existing `RuleForEach(x => x.Lines).ChildRules(...)` in [RefundOrderValidator](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L11-L20), next to the `Quantity` rule. An unknown but non-empty line id still reaches `order.Lines.Single(...)` at [RefundOrder.cs:36](../../../src/NetShopifyLite.Application/Orders/RefundOrder.cs#L36-L36) and throws, so a non-empty rule is shape validation only. "Line belongs to this order" needs a database lookup, which means either a DB-backed `MustAsync` rule (see the failure mode above) or a check in the handler or domain.

## Pattern: Domain State Machine

**Problem:** Illegal order transitions should be impossible to perform accidentally.

**General shape:** Private setters, behavior methods, explicit status checks, domain exceptions.

**Real example:** [Order.MarkPaymentSucceeded](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L89-L97)

**Second:** [Order.Refund](../../../src/NetShopifyLite.Domain/Sales/OrderModels.cs#L128-L148)

**Why it works:** Callers cannot directly set `FinancialStatus`; they must use methods that append timeline events.

**Failure modes:** The state machine is only as complete as its methods; missing transitions become hidden requirements.

**Use when:** Financial, inventory, or fulfillment state has real business consequences.

**Avoid when:** The entity is a simple lookup table.

**Drill:** Build a transition table for every `OrderStatus`. Mark which transitions are implemented, missing, or intentionally impossible.

## Pattern: EF Owned Value Object

**Problem:** Money needs amount and currency without a separate table.

**General shape:** Domain record plus EF `OwnsOne` mapping.

**Real example:** [Money](../../../src/NetShopifyLite.Domain/ValueObjects/Money.cs#L5-L30)

**Second:** [OwnMoney](../../../src/NetShopifyLite.Infrastructure/Persistence/AppDbContext.cs#L144-L150)

**Why it works:** The domain gets a typed value object while the database gets decimal/currency columns.

**Failure modes:** Currency validation is minimal; EF owned types need careful migration review.

**Use when:** A value has behavior but no independent identity.

**Avoid when:** The value must be queried, referenced, or audited as its own aggregate.

**Drill:** Explain why `decimal` is used for money and what would break if `double` were used.

## Pattern: Deterministic Fake External Provider

**Problem:** Payment integration needs testing without a real gateway.

**General shape:** Interface in application, fake implementation in infrastructure.

**Real example:** [FakePaymentProvider](../../../src/NetShopifyLite.Infrastructure/Payments/FakePaymentProvider.cs#L6-L37)

**Second:** [IPaymentProvider](../../../src/NetShopifyLite.Application/Abstractions/IPaymentProvider.cs#L1-L12)

**Why it works:** Tests and demos can force success, failure, and delay via idempotency key text.

**Failure modes:** A fake can hide gateway semantics: authorization vs capture, partial capture, webhook reconciliation.

**Use when:** You need a deterministic seam around a side effect.

**Avoid when:** The fake is treated as production-equivalent.

**Drill:** List three real payment provider behaviors not modeled here.

## Pattern: React Query Server State

**Problem:** Loading, caching, invalidation, and async errors should not be hand-rolled per component.

**General shape:** `useQuery` for reads, `useMutation` for writes, invalidate affected keys.

**Real example:** [ProductsAdmin](../../../frontend/src/App.tsx#L170-L208)

**Second:** [OrdersAdmin](../../../frontend/src/App.tsx#L224-L262)

**Why it works:** UI state is local; server state flows through query keys.

**Failure modes:** Key drift, missing invalidation, and untyped API bodies.

**Use when:** The UI consumes REST/JSON server state.

**Avoid when:** State is purely local interaction state.

**Drill:** After a refund, which query is invalidated? What else might need invalidation if the dashboard is visible?
