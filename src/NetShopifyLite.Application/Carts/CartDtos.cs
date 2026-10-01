using NetShopifyLite.Domain.Sales;

namespace NetShopifyLite.Application.Carts;

public sealed record CartLineDto(Guid Id, Guid VariantId, string Sku, string Title, int Quantity, decimal UnitPrice, string Currency);
public sealed record CartDto(Guid Id, Guid? CustomerId, DateTimeOffset ExpiresAt, IReadOnlyList<CartLineDto> Lines);

public static class CartMappings
{
    public static CartDto ToDto(this Cart cart) =>
        new(
            cart.Id,
            cart.CustomerId,
            cart.ExpiresAt,
            cart.Lines.Select(l => new CartLineDto(l.Id, l.VariantId, l.Sku, l.Title, l.Quantity, l.PriceSnapshot.Amount, l.PriceSnapshot.Currency)).ToList());
}
