using FluentAssertions;
using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.Sales;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.UnitTests;

public sealed class OrderStateMachineTests
{
    [Fact]
    public void Paid_order_can_be_partially_refunded_and_records_timeline()
    {
        var order = Order.Create(
            Guid.NewGuid(),
            "casey@example.com",
            "USD",
            [new OrderLineDraft(Guid.NewGuid(), "TEE-BLK-M", "Everyday Tee", 2, new Money(24m, "USD"))],
            null,
            Money.Zero("USD"));

        order.MarkPaymentSucceeded("pay_123", order.Total);
        var line = order.Lines.Single();

        order.Refund(new Dictionary<Guid, int> { [line.Id] = 1 }, restock: true, providerRefundId: "ref_123");

        order.FinancialStatus.Should().Be(FinancialStatus.PartiallyRefunded);
        order.Timeline.Should().Contain(e => e.Type == "refund.created");
    }

    [Fact]
    public void Pending_order_cannot_be_fulfilled()
    {
        var order = Order.Create(
            Guid.NewGuid(),
            "casey@example.com",
            "USD",
            [new OrderLineDraft(Guid.NewGuid(), "MUG-WHT-12", "Ceramic Mug", 1, new Money(14m, "USD"))],
            null,
            Money.Zero("USD"));

        var act = () => order.AddFulfillment("TRACK123", new Dictionary<Guid, int> { [order.Lines.Single().Id] = 1 });

        act.Should().Throw<DomainException>().WithMessage("Only paid orders can be fulfilled.");
    }
}
