using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Domain.Sales;

public enum DiscountType
{
    Percentage = 0,
    FixedAmount = 1,
    FreeShipping = 2
}

public sealed class DiscountCode : Entity
{
    private DiscountCode() { }
    public DiscountCode(string code, DiscountType type, decimal value, Money? minimumSpend, int? usageLimit, DateTimeOffset startsAt, DateTimeOffset? endsAt)
    {
        Code = code.Trim().ToUpperInvariant();
        Type = type;
        Value = value;
        MinimumSpend = minimumSpend;
        UsageLimit = usageLimit;
        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public string Code { get; private set; } = string.Empty;
    public DiscountType Type { get; private set; }
    public decimal Value { get; private set; }
    public Money? MinimumSpend { get; private set; }
    public int? UsageLimit { get; private set; }
    public int TimesUsed { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset? EndsAt { get; private set; }

    public Money Calculate(Money subtotal, DateTimeOffset now)
    {
        if (now < StartsAt || (EndsAt is not null && now > EndsAt)) return Money.Zero(subtotal.Currency);
        if (UsageLimit is not null && TimesUsed >= UsageLimit) return Money.Zero(subtotal.Currency);
        if (MinimumSpend is not null && subtotal.Amount < MinimumSpend.Amount) return Money.Zero(subtotal.Currency);

        return Type switch
        {
            DiscountType.Percentage => new Money(decimal.Round(subtotal.Amount * Value / 100m, 2), subtotal.Currency),
            DiscountType.FixedAmount => new Money(Math.Min(Value, subtotal.Amount), subtotal.Currency),
            DiscountType.FreeShipping => Money.Zero(subtotal.Currency),
            _ => Money.Zero(subtotal.Currency)
        };
    }

    public void MarkUsed()
    {
        TimesUsed++;
        Touch();
    }
}
