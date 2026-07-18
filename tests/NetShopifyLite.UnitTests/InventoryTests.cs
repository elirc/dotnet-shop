using FluentAssertions;
using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.Inventory;

namespace NetShopifyLite.UnitTests;

public sealed class InventoryTests
{
    [Fact]
    public void Reservation_commit_and_release_update_available_reserved_and_on_hand()
    {
        var level = new InventoryLevel(Guid.NewGuid(), Guid.NewGuid(), 10);

        level.Reserve(4);
        level.Available.Should().Be(6);
        level.Reserved.Should().Be(4);

        level.CommitReserved(3);
        level.OnHand.Should().Be(7);
        level.Reserved.Should().Be(1);

        level.ReleaseReserved(1);
        level.Available.Should().Be(7);
        level.Reserved.Should().Be(0);
    }

    [Fact]
    public void Cannot_reserve_more_than_available()
    {
        var level = new InventoryLevel(Guid.NewGuid(), Guid.NewGuid(), 2);

        var act = () => level.Reserve(3);

        act.Should().Throw<DomainException>().WithMessage("Insufficient stock available.");
    }
}
