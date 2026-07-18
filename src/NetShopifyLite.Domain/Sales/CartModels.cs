using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Domain.Sales;

public sealed class Cart : Entity
{
    private readonly List<CartLine> _lines = [];

    private Cart() { }
    public Cart(Guid? customerId, string guestKey, DateTimeOffset expiresAt)
    {
        CustomerId = customerId;
        GuestKey = guestKey;
        ExpiresAt = expiresAt;
    }

    public Guid? CustomerId { get; private set; }
    public string GuestKey { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; private set; }
    public IReadOnlyCollection<CartLine> Lines => _lines;

    public void AddLine(Guid variantId, string sku, string title, int quantity, Money priceSnapshot)
    {
        var existing = _lines.SingleOrDefault(l => l.VariantId == variantId);
        if (existing is null)
        {
            _lines.Add(new CartLine(Id, variantId, sku, title, quantity, priceSnapshot));
        }
        else
        {
            existing.Increase(quantity);
        }

        Touch();
    }

    public void MergeIntoCustomer(Guid customerId)
    {
        CustomerId = customerId;
        GuestKey = string.Empty;
        Touch();
    }
}

public sealed class CartLine : Entity
{
    private CartLine() { }
    public CartLine(Guid cartId, Guid variantId, string sku, string title, int quantity, Money priceSnapshot)
    {
        CartId = cartId;
        VariantId = variantId;
        Sku = sku;
        Title = title;
        Quantity = quantity;
        PriceSnapshot = priceSnapshot;
    }

    public Guid CartId { get; private set; }
    public Guid VariantId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public Money PriceSnapshot { get; private set; } = Money.Zero("USD");

    public void Increase(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be positive.");
        Quantity += quantity;
        Touch();
    }
}
