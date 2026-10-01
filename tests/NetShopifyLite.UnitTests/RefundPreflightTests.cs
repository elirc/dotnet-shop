using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.Sales;
using NetShopifyLite.Domain.ValueObjects;
using Xunit;

namespace NetShopifyLite.UnitTests;

public sealed class RefundPreflightTests
{
    private static Order Paid(decimal discount = 0)
    {
        var order = Order.Create(Guid.NewGuid(), "test@example.test", "USD", [
            new(Guid.NewGuid(), "A", "First", 2, new Money(10m, "USD")),
            new(Guid.NewGuid(), "B", "Second", 1, new Money(20m, "USD"))], null, new Money(discount, "USD"));
        order.MarkPaymentSucceeded("paid", order.Total);
        return order;
    }

    [Fact]
    public void Late_invalid_line_preserves_every_line_timestamp_refund_and_timeline()
    {
        var order = Paid(); var lines = order.Lines.ToArray();
        var before = lines.Select(line => (line.QuantityRefunded, line.UpdatedAt)).ToArray();
        var updated = order.UpdatedAt; var events = order.Timeline.Count;
        Assert.Throws<DomainException>(() => order.Refund(new Dictionary<Guid, int> { [lines[0].Id] = 1, [lines[1].Id] = 2 }, false, "refund"));
        Assert.Equal(before, lines.Select(line => (line.QuantityRefunded, line.UpdatedAt)).ToArray());
        Assert.Equal(updated, order.UpdatedAt); Assert.Equal(events, order.Timeline.Count); Assert.Empty(order.Refunds);
    }

    [Fact]
    public void Empty_foreign_zero_negative_and_extreme_quantities_are_rejected_without_mutation()
    {
        var order = Paid(); var line = order.Lines.First();
        foreach (var quantity in new[] { 0, -1, int.MaxValue })
            Assert.Throws<DomainException>(() => order.Refund(new Dictionary<Guid, int> { [line.Id] = quantity }, false, "refund"));
        Assert.Throws<DomainException>(() => order.PreflightRefund(new Dictionary<Guid, int>()));
        Assert.Throws<DomainException>(() => order.PreflightRefund(new Dictionary<Guid, int> { [Guid.NewGuid()] = 1 }));
        Assert.Equal(0, line.QuantityRefunded); Assert.Empty(order.Refunds);
    }

    [Fact]
    public void Discounted_orders_fail_before_any_refund_mutation()
    {
        var order = Paid(10m); var line = order.Lines.First();
        Assert.Throws<DomainException>(() => order.Refund(new Dictionary<Guid, int> { [line.Id] = 1 }, false, "refund"));
        Assert.Equal(0, line.QuantityRefunded); Assert.Equal(FinancialStatus.Paid, order.FinancialStatus);
    }

    [Fact]
    public void Pure_plan_and_partial_then_full_refund_preserve_the_paid_total()
    {
        var order = Paid(); var lines = order.Lines.ToArray();
        var first = new Dictionary<Guid, int> { [lines[0].Id] = 1 };
        Assert.Equal(10m, order.PreflightRefund(first).Total.Amount);
        Assert.Equal(0, lines[0].QuantityRefunded);
        order.Refund(first, false, "first");
        order.Refund(new Dictionary<Guid, int> { [lines[0].Id] = 1, [lines[1].Id] = 1 }, false, "second");
        Assert.Equal(FinancialStatus.Refunded, order.FinancialStatus);
        Assert.Equal(order.Total.Amount, order.Refunds.Sum(refund => refund.Total.Amount));
    }
}
