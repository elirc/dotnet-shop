using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Domain.Customers;

public sealed class Customer : Entity
{
    private Customer() { }
    public Customer(string email, string firstName, string lastName)
    {
        Email = email.Trim().ToLowerInvariant();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
    }

    public string Email { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public int OrderCount { get; private set; }
    public Money LifetimeValue { get; private set; } = Money.Zero("USD");

    public void RecordOrder(Money orderTotal)
    {
        OrderCount++;
        LifetimeValue = LifetimeValue.Add(orderTotal);
        Touch();
    }
}
