using NetShopifyLite.Domain.Sales;

namespace NetShopifyLite.Application.Orders;

public sealed record OrderLineDto(Guid Id, Guid VariantId, string Sku, string Title, int Quantity, int QuantityFulfilled, int QuantityRefunded, decimal UnitPrice);
public sealed record TimelineDto(DateTimeOffset CreatedAt, string Type, string Message);
public sealed record OrderDto(
    Guid Id,
    string Email,
    OrderStatus Status,
    FinancialStatus FinancialStatus,
    decimal Total,
    string Currency,
    IReadOnlyList<OrderLineDto> Lines,
    IReadOnlyList<TimelineDto> Timeline);

public static class OrderMappings
{
    public static OrderDto ToDto(this Order order) =>
        new(
            order.Id,
            order.Email,
            order.Status,
            order.FinancialStatus,
            order.Total.Amount,
            order.Total.Currency,
            order.Lines.Select(l => new OrderLineDto(l.Id, l.VariantId, l.Sku, l.Title, l.Quantity, l.QuantityFulfilled, l.QuantityRefunded, l.UnitPrice.Amount)).ToList(),
            order.Timeline.OrderBy(t => t.CreatedAt).Select(t => new TimelineDto(t.CreatedAt, t.Type, t.Message)).ToList());
}
