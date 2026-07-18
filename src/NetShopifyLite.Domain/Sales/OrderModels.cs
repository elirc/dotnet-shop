using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Domain.Sales;

public enum OrderStatus
{
    Pending = 0,
    Paid = 1,
    PartiallyFulfilled = 2,
    Fulfilled = 3,
    Completed = 4,
    Cancelled = 5,
    PaymentFailed = 6
}

public enum FinancialStatus
{
    Pending = 0,
    Paid = 1,
    PartiallyRefunded = 2,
    Refunded = 3,
    Failed = 4,
    Cancelled = 5
}

public enum PaymentStatus
{
    IntentCreated = 0,
    Succeeded = 1,
    Failed = 2,
    Refunded = 3
}

public sealed class Order : Entity
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<Payment> _payments = [];
    private readonly List<Refund> _refunds = [];
    private readonly List<Fulfillment> _fulfillments = [];
    private readonly List<OrderTimelineEvent> _timeline = [];

    private Order() { }

    private Order(Guid customerId, string email, string currency)
    {
        CustomerId = customerId;
        Email = email;
        Currency = currency;
        Status = OrderStatus.Pending;
        FinancialStatus = FinancialStatus.Pending;
        AddTimeline("order.created", "Order created.");
    }

    public Guid CustomerId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string Currency { get; private set; } = "USD";
    public OrderStatus Status { get; private set; }
    public FinancialStatus FinancialStatus { get; private set; }
    public Money Subtotal { get; private set; } = Money.Zero("USD");
    public Money DiscountTotal { get; private set; } = Money.Zero("USD");
    public Money Total { get; private set; } = Money.Zero("USD");
    public string? DiscountCode { get; private set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines;
    public IReadOnlyCollection<Payment> Payments => _payments;
    public IReadOnlyCollection<Refund> Refunds => _refunds;
    public IReadOnlyCollection<Fulfillment> Fulfillments => _fulfillments;
    public IReadOnlyCollection<OrderTimelineEvent> Timeline => _timeline;

    public static Order Create(Guid customerId, string email, string currency, IEnumerable<OrderLineDraft> drafts, string? discountCode, Money discount)
    {
        var order = new Order(customerId, email, currency) { DiscountCode = discountCode };
        foreach (var draft in drafts)
        {
            order._lines.Add(new OrderLine(draft.VariantId, draft.Sku, draft.Title, draft.Quantity, draft.Price));
        }

        if (!order._lines.Any()) throw new DomainException("Order must contain at least one line.");

        order.Subtotal = order._lines
            .Select(line => line.LineTotal)
            .Aggregate(Money.Zero(currency), (sum, next) => sum.Add(next));
        order.DiscountTotal = discount;
        order.Total = order.Subtotal.Subtract(discount);
        order.AddTimeline("order.priced", $"Order total is {order.Total.Amount} {order.Total.Currency}.");
        return order;
    }

    public void MarkPaymentSucceeded(string providerPaymentId, Money amount)
    {
        EnsureStatus(OrderStatus.Pending);
        _payments.Add(new Payment(Id, providerPaymentId, amount, PaymentStatus.Succeeded));
        Status = OrderStatus.Paid;
        FinancialStatus = FinancialStatus.Paid;
        AddTimeline("payment.succeeded", $"Payment succeeded for {amount.Amount} {amount.Currency}.");
        Touch();
    }

    public void MarkPaymentFailed(string reason)
    {
        EnsureStatus(OrderStatus.Pending);
        _payments.Add(new Payment(Id, string.Empty, Total, PaymentStatus.Failed) { FailureReason = reason });
        Status = OrderStatus.PaymentFailed;
        FinancialStatus = FinancialStatus.Failed;
        AddTimeline("payment.failed", reason);
        Touch();
    }

    public void AddFulfillment(string trackingNumber, IReadOnlyDictionary<Guid, int> quantitiesByLineId)
    {
        if (Status is not (OrderStatus.Paid or OrderStatus.PartiallyFulfilled))
        {
            throw new DomainException("Only paid orders can be fulfilled.");
        }

        foreach (var (lineId, quantity) in quantitiesByLineId)
        {
            var line = _lines.SingleOrDefault(l => l.Id == lineId) ?? throw new DomainException("Fulfillment line not found.");
            line.MarkFulfilled(quantity);
        }

        _fulfillments.Add(new Fulfillment(Id, trackingNumber));
        Status = _lines.All(l => l.QuantityFulfilled == l.Quantity) ? OrderStatus.Fulfilled : OrderStatus.PartiallyFulfilled;
        AddTimeline("fulfillment.created", $"Fulfillment created with tracking {trackingNumber}.");
        Touch();
    }

    public Refund Refund(IReadOnlyDictionary<Guid, int> quantitiesByLineId, bool restock, string providerRefundId)
    {
        if (FinancialStatus is not (FinancialStatus.Paid or FinancialStatus.PartiallyRefunded))
        {
            throw new DomainException("Only paid orders can be refunded.");
        }

        var refund = new Refund(Id, providerRefundId, restock);
        foreach (var (lineId, quantity) in quantitiesByLineId)
        {
            var line = _lines.SingleOrDefault(l => l.Id == lineId) ?? throw new DomainException("Refund line not found.");
            var amount = line.Refund(quantity);
            refund.AddLine(line.Id, line.VariantId, quantity, amount);
        }

        _refunds.Add(refund);
        FinancialStatus = _lines.All(l => l.QuantityRefunded == l.Quantity) ? FinancialStatus.Refunded : FinancialStatus.PartiallyRefunded;
        AddTimeline("refund.created", $"Refund created for {refund.Total.Amount} {refund.Total.Currency}.");
        Touch();
        return refund;
    }

    public void Cancel(string reason)
    {
        if (Status is OrderStatus.Fulfilled or OrderStatus.Completed)
        {
            throw new DomainException("Fulfilled orders cannot be cancelled.");
        }

        Status = OrderStatus.Cancelled;
        FinancialStatus = FinancialStatus.Cancelled;
        AddTimeline("order.cancelled", reason);
        Touch();
    }

    public void Complete()
    {
        EnsureStatus(OrderStatus.Fulfilled);
        Status = OrderStatus.Completed;
        AddTimeline("order.completed", "Order completed.");
        Touch();
    }

    private void EnsureStatus(OrderStatus expected)
    {
        if (Status != expected)
        {
            throw new DomainException($"Order status must be {expected}; current status is {Status}.");
        }
    }

    private void AddTimeline(string type, string message)
    {
        _timeline.Add(new OrderTimelineEvent(Id, type, message));
    }
}

public sealed record OrderLineDraft(Guid VariantId, string Sku, string Title, int Quantity, Money Price);

public sealed class OrderLine : Entity
{
    private OrderLine() { }
    public OrderLine(Guid variantId, string sku, string title, int quantity, Money unitPrice)
    {
        if (quantity <= 0) throw new DomainException("Order line quantity must be positive.");
        VariantId = variantId;
        Sku = sku;
        Title = title;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineTotal = unitPrice.Multiply(quantity);
    }

    public Guid VariantId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public int QuantityFulfilled { get; private set; }
    public int QuantityRefunded { get; private set; }
    public Money UnitPrice { get; private set; } = Money.Zero("USD");
    public Money LineTotal { get; private set; } = Money.Zero("USD");

    public void MarkFulfilled(int quantity)
    {
        if (QuantityFulfilled + quantity > Quantity) throw new DomainException("Cannot over-fulfill line.");
        QuantityFulfilled += quantity;
        Touch();
    }

    public Money Refund(int quantity)
    {
        if (QuantityRefunded + quantity > Quantity) throw new DomainException("Cannot over-refund line.");
        QuantityRefunded += quantity;
        Touch();
        return UnitPrice.Multiply(quantity);
    }
}

public sealed class Payment : Entity
{
    private Payment() { }
    public Payment(Guid orderId, string providerPaymentId, Money amount, PaymentStatus status)
    {
        OrderId = orderId;
        ProviderPaymentId = providerPaymentId;
        Amount = amount;
        Status = status;
    }

    public Guid OrderId { get; private set; }
    public string ProviderPaymentId { get; private set; } = string.Empty;
    public Money Amount { get; private set; } = Money.Zero("USD");
    public PaymentStatus Status { get; private set; }
    public string? FailureReason { get; init; }
}

public sealed class Refund : Entity
{
    private readonly List<RefundLine> _lines = [];

    private Refund() { }
    public Refund(Guid orderId, string providerRefundId, bool restock)
    {
        OrderId = orderId;
        ProviderRefundId = providerRefundId;
        Restock = restock;
    }

    public Guid OrderId { get; private set; }
    public string ProviderRefundId { get; private set; } = string.Empty;
    public bool Restock { get; private set; }
    public Money Total { get; private set; } = Money.Zero("USD");
    public IReadOnlyCollection<RefundLine> Lines => _lines;

    public void AddLine(Guid orderLineId, Guid variantId, int quantity, Money amount)
    {
        _lines.Add(new RefundLine(Id, orderLineId, variantId, quantity, amount));
        Total = _lines.Select(l => l.Amount).Aggregate(Money.Zero(amount.Currency), (sum, next) => sum.Add(next));
    }
}

public sealed class RefundLine : Entity
{
    private RefundLine() { }
    public RefundLine(Guid refundId, Guid orderLineId, Guid variantId, int quantity, Money amount)
    {
        RefundId = refundId;
        OrderLineId = orderLineId;
        VariantId = variantId;
        Quantity = quantity;
        Amount = amount;
    }

    public Guid RefundId { get; private set; }
    public Guid OrderLineId { get; private set; }
    public Guid VariantId { get; private set; }
    public int Quantity { get; private set; }
    public Money Amount { get; private set; } = Money.Zero("USD");
}

public sealed class Fulfillment : Entity
{
    private Fulfillment() { }
    public Fulfillment(Guid orderId, string trackingNumber)
    {
        OrderId = orderId;
        TrackingNumber = trackingNumber;
    }

    public Guid OrderId { get; private set; }
    public string TrackingNumber { get; private set; } = string.Empty;
}

public sealed class OrderTimelineEvent : Entity
{
    private OrderTimelineEvent() { }
    public OrderTimelineEvent(Guid orderId, string type, string message)
    {
        OrderId = orderId;
        Type = type;
        Message = message;
    }

    public Guid OrderId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
}
