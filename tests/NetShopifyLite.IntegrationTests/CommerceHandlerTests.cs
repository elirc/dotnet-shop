using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Application.Orders;
using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.Customers;
using NetShopifyLite.Domain.Inventory;
using NetShopifyLite.Domain.Sales;
using NetShopifyLite.Domain.ValueObjects;
using NetShopifyLite.Infrastructure.Persistence;
using Xunit;

namespace NetShopifyLite.IntegrationTests;

[Collection("Postgres")]
public sealed class CommerceHandlerTests(PostgresFixture database)
{
    private static string Key() => Guid.NewGuid().ToString("N");
    private static async Task<Order> SeedOrder(AppDbContext db, bool paid = true, decimal discount = 0)
    {
        var order = Order.Create(Guid.NewGuid(), "test@example.test", "USD", [
            new(Guid.NewGuid(), "A", "First", 2, new Money(10m, "USD")),
            new(Guid.NewGuid(), "B", "Second", 1, new Money(20m, "USD"))], null, new Money(discount, "USD"));
        if (paid) order.MarkPaymentSucceeded("payment", order.Total);
        db.Orders.Add(order); await db.SaveChangesAsync(); return order;
    }

    private static async Task<(Cart Cart, Customer Customer, InventoryLevel First, InventoryLevel Second)> SeedCart(AppDbContext db, int secondStock = 2)
    {
        var customer = new Customer(Key() + "@example.test", "Test", "Buyer");
        var cart = new Cart(customer.Id, "", DateTimeOffset.UtcNow.AddDays(1));
        var first = new InventoryLevel(Guid.NewGuid(), Guid.NewGuid(), 5);
        var second = new InventoryLevel(Guid.NewGuid(), Guid.NewGuid(), secondStock);
        cart.AddLine(first.VariantId, "A", "First", 2, new Money(10m, "USD"));
        cart.AddLine(second.VariantId, "B", "Second", 2, new Money(20m, "USD"));
        db.Customers.Add(customer); db.Carts.Add(cart); db.InventoryLevels.AddRange(first, second);
        await db.SaveChangesAsync(); return (cart, customer, first, second);
    }

    [Fact]
    public async Task Invalid_refund_batches_never_call_provider_or_mutate_aggregate()
    {
        await using var db = database.CreateContext(); var order = await SeedOrder(db); var lines = order.Lines.ToArray();
        var provider = new RecordingPayments(); var handler = new RefundOrderHandler(db, provider);
        IReadOnlyList<RefundLineRequest>[] requests = [[], [new(lines[0].Id, 0)], [new(lines[0].Id, 1), new(lines[0].Id, 1)],
            [new(Guid.NewGuid(), 1)], [new(lines[0].Id, 1), new(lines[1].Id, int.MaxValue)]];
        for (var index = 0; index < requests.Length; index++)
        {
            var failure = await Record.ExceptionAsync(() => handler.Handle(new(order.Id, requests[index], false, Key()), default));
            if (index < 2) Assert.IsType<ValidationException>(failure);
            else Assert.IsType<DomainException>(failure);
        }
        Assert.Equal(0, provider.RefundCalls); Assert.All(order.Lines, line => Assert.Equal(0, line.QuantityRefunded)); Assert.Empty(order.Refunds);
        await using var check = database.CreateContext();
        Assert.Empty((await check.Orders.Include(row => row.Refunds).SingleAsync(row => row.Id == order.Id)).Refunds);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 10)]
    public async Task Pending_and_discounted_orders_are_rejected_before_provider(bool paid, int discount)
    {
        await using var db = database.CreateContext(); var order = await SeedOrder(db, paid, discount); var provider = new RecordingPayments();
        await Assert.ThrowsAsync<DomainException>(() => new RefundOrderHandler(db, provider).Handle(new(order.Id, [new(order.Lines.First().Id, 1)], false, Key()), default));
        Assert.Equal(0, provider.RefundCalls); Assert.Empty(order.Refunds);
    }

    [Fact]
    public async Task Missing_restock_target_is_preflighted_before_provider()
    {
        await using var db = database.CreateContext(); var order = await SeedOrder(db); var provider = new RecordingPayments();
        await Assert.ThrowsAsync<DomainException>(() => new RefundOrderHandler(db, provider).Handle(new(order.Id, [new(order.Lines.First().Id, 1)], true, Key()), default));
        Assert.Equal(0, provider.RefundCalls); Assert.Empty(order.Refunds);
    }

    [Fact]
    public async Task Matching_refund_replays_once_and_changed_quantity_or_restock_conflicts()
    {
        await using var db = database.CreateContext(); var order = await SeedOrder(db); var provider = new RecordingPayments(); var handler = new RefundOrderHandler(db, provider);
        var request = new RefundOrderCommand(order.Id, [new(order.Lines.First().Id, 1)], false, Key());
        var first = await handler.Handle(request, default); var replay = await handler.Handle(request, default);
        Assert.Equal(first.Id, replay.Id); Assert.Equal(1, provider.RefundCalls); Assert.Equal(10m, provider.LastRefund!.Amount);
        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(request with { Restock = true }, default));
        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(request with { Lines = [new(order.Lines.First().Id, 2)] }, default));
        Assert.Equal(1, provider.RefundCalls); Assert.Single(order.Refunds);
    }

    [Fact]
    public async Task Successful_restock_and_full_refund_are_persisted_with_request_identity()
    {
        await using var db = database.CreateContext(); var order = await SeedOrder(db);
        foreach (var line in order.Lines) db.InventoryLevels.Add(new InventoryLevel(line.VariantId, Guid.NewGuid(), 0));
        await db.SaveChangesAsync(); var provider = new RecordingPayments(); var key = Key();
        await new RefundOrderHandler(db, provider).Handle(new(order.Id, order.Lines.Select(line => new RefundLineRequest(line.Id, line.Quantity)).ToArray(), true, key), default);
        await using var check = database.CreateContext();
        var stored = await check.Orders.SingleAsync(row => row.Id == order.Id);
        Assert.Equal(FinancialStatus.Refunded, stored.FinancialStatus);
        foreach (var line in order.Lines) Assert.Equal(line.Quantity, (await check.InventoryLevels.SingleAsync(row => row.VariantId == line.VariantId)).OnHand);
        Assert.NotNull((await check.IdempotencyRecords.SingleAsync(row => row.Key == key)).RequestFingerprint);
        Assert.Equal(order.Total, provider.LastRefund);
    }

    [Fact]
    public async Task Provider_refund_decline_leaves_all_quantities_and_history_unchanged()
    {
        await using var db = database.CreateContext(); var order = await SeedOrder(db); var provider = new RecordingPayments { Succeeds = false };
        await Assert.ThrowsAsync<InvalidOperationException>(() => new RefundOrderHandler(db, provider).Handle(new(order.Id, [new(order.Lines.First().Id, 1)], false, Key()), default));
        Assert.Equal(1, provider.RefundCalls); Assert.Empty(order.Refunds); Assert.All(order.Lines, line => Assert.Equal(0, line.QuantityRefunded));
    }

    [Fact]
    public async Task Late_inventory_failure_leaves_earlier_stock_unchanged_and_makes_no_payment_call()
    {
        await using var db = database.CreateContext(); var (cart, customer, first, _) = await SeedCart(db, 0); var provider = new RecordingPayments();
        await Assert.ThrowsAsync<DomainException>(() => new CheckoutHandler(db, provider).Handle(new(cart.Id, customer.Id, customer.Email, null, Key()), default));
        Assert.Equal(5, first.Available); Assert.Equal(0, first.Reserved); Assert.Equal(0, provider.PaymentCalls);
        await using var check = database.CreateContext(); Assert.Equal(5, (await check.InventoryLevels.SingleAsync(row => row.Id == first.Id)).Available);
    }

    [Fact]
    public async Task Checkout_replays_matching_identity_and_rejects_different_customer_email_or_cart()
    {
        await using var db = database.CreateContext(); var (cart, customer, first, _) = await SeedCart(db); var provider = new RecordingPayments(); var handler = new CheckoutHandler(db, provider);
        var request = new CheckoutCommand(cart.Id, customer.Id, customer.Email, null, Key());
        var created = await handler.Handle(request, default); var replay = await handler.Handle(request, default);
        Assert.Equal(created.Id, replay.Id); Assert.Equal(1, provider.PaymentCalls); Assert.Equal(2, first.Reserved);
        foreach (var changed in new[] { request with { CustomerId = Guid.NewGuid() }, request with { Email = "another@example.test" }, request with { CartId = Guid.NewGuid() } })
            await Assert.ThrowsAsync<DomainException>(() => handler.Handle(changed, default));
        Assert.Equal(1, provider.PaymentCalls);
    }

    [Fact]
    public async Task Legacy_idempotency_records_fail_closed_without_exposing_an_order()
    {
        await using var db = database.CreateContext(); var key = Key();
        db.IdempotencyRecords.Add(new IdempotencyRecord { Key = key, Endpoint = "checkout", ResourceId = Guid.NewGuid() }); await db.SaveChangesAsync();
        var provider = new RecordingPayments();
        await Assert.ThrowsAsync<DomainException>(() => new CheckoutHandler(db, provider).Handle(new(Guid.NewGuid(), Guid.NewGuid(), "test@example.test", null, key), default));
        Assert.Equal(0, provider.PaymentCalls);
    }

    [Fact]
    public async Task Invalid_checkout_and_wrong_cart_owner_fail_before_payment_or_reservation()
    {
        await using var db = database.CreateContext(); var (cart, customer, first, _) = await SeedCart(db); var provider = new RecordingPayments(); var handler = new CheckoutHandler(db, provider);
        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(new(cart.Id, customer.Id, "bad", null, Key()), default));
        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new(cart.Id, Guid.NewGuid(), customer.Email, null, Key()), default));
        Assert.Equal(0, provider.PaymentCalls); Assert.Equal(0, first.Reserved);
    }

    private sealed class RecordingPayments : IPaymentProvider
    {
        public bool Succeeds { get; init; } = true;
        public int PaymentCalls { get; private set; }
        public int RefundCalls { get; private set; }
        public Money? LastRefund { get; private set; }
        public Task<PaymentIntentResult> CreatePaymentIntentAsync(string key, Money amount, CancellationToken token)
        { PaymentCalls++; return Task.FromResult(new PaymentIntentResult(Succeeds, "pay-" + key, Succeeds ? null : "declined")); }
        public Task<RefundResult> RefundAsync(string key, string payment, Money amount, CancellationToken token)
        { RefundCalls++; LastRefund = amount; return Task.FromResult(new RefundResult(Succeeds, "refund-" + key, Succeeds ? null : "declined")); }
    }
}
