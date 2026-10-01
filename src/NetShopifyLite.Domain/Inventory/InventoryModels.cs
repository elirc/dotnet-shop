using NetShopifyLite.Domain.Common;

namespace NetShopifyLite.Domain.Inventory;

public sealed class Location : Entity
{
    private Location() { }
    public Location(string name) => Name = name.Trim();
    public string Name { get; private set; } = string.Empty;
}

public sealed class InventoryLevel : Entity
{
    private readonly List<InventoryAdjustment> _adjustments = [];

    private InventoryLevel() { }
    public InventoryLevel(Guid variantId, Guid locationId, int onHand)
    {
        VariantId = variantId;
        LocationId = locationId;
        OnHand = onHand;
        Available = onHand;
    }

    public Guid VariantId { get; private set; }
    public Guid LocationId { get; private set; }
    public int OnHand { get; private set; }
    public int Reserved { get; private set; }
    public int Available { get; private set; }
    public IReadOnlyCollection<InventoryAdjustment> Adjustments => _adjustments;

    public void Adjust(int delta, string reasonCode, string note)
    {
        OnHand += delta;
        Available += delta;
        _adjustments.Add(new InventoryAdjustment(Id, delta, reasonCode, note));
        Touch();
    }

    public void Reserve(int quantity)
    {
        ValidateReservation(quantity);
        Available -= quantity;
        Reserved += quantity;
        Touch();
    }

    public void ValidateReservation(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Reservation quantity must be positive.");
        if (Available < quantity) throw new DomainException("Insufficient stock available.");
        if (Reserved > int.MaxValue - quantity) throw new DomainException("Reserved stock would overflow.");
    }

    public void CommitReserved(int quantity)
    {
        if (Reserved < quantity) throw new DomainException("Cannot commit more stock than reserved.");
        Reserved -= quantity;
        OnHand -= quantity;
        Touch();
    }

    public void ReleaseReserved(int quantity)
    {
        if (Reserved < quantity) throw new DomainException("Cannot release more stock than reserved.");
        Reserved -= quantity;
        Available += quantity;
        Touch();
    }

    public void Restock(int quantity, string reasonCode)
    {
        ValidateRestock(quantity);
        Adjust(quantity, reasonCode, "Refund restock");
    }

    public void ValidateRestock(int quantity)
    {
        if (quantity <= 0 || OnHand > int.MaxValue - quantity || Available > int.MaxValue - quantity)
            throw new DomainException("Restock quantity is invalid or would overflow inventory.");
    }
}

public sealed class InventoryAdjustment : Entity
{
    private InventoryAdjustment() { }
    public InventoryAdjustment(Guid inventoryLevelId, int delta, string reasonCode, string note)
    {
        InventoryLevelId = inventoryLevelId;
        Delta = delta;
        ReasonCode = reasonCode;
        Note = note;
    }

    public Guid InventoryLevelId { get; private set; }
    public int Delta { get; private set; }
    public string ReasonCode { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;
}
