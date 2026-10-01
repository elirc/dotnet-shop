using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Infrastructure.Payments;

public sealed class FakePaymentProvider : IPaymentProvider
{
    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(string idempotencyKey, Money amount, CancellationToken cancellationToken)
    {
        if (idempotencyKey.Contains("delay", StringComparison.OrdinalIgnoreCase))
        {
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }

        if (idempotencyKey.Contains("fail", StringComparison.OrdinalIgnoreCase))
        {
            return new PaymentIntentResult(false, string.Empty, "Fake provider forced failure.");
        }

        return new PaymentIntentResult(true, $"pay_fake_{Guid.NewGuid():N}", null);
    }

    public async Task<RefundResult> RefundAsync(string idempotencyKey, string providerPaymentId, Money amount, CancellationToken cancellationToken)
    {
        if (idempotencyKey.Contains("delay", StringComparison.OrdinalIgnoreCase))
        {
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }

        if (idempotencyKey.Contains("fail", StringComparison.OrdinalIgnoreCase))
        {
            return new RefundResult(false, string.Empty, "Fake provider forced refund failure.");
        }

        return new RefundResult(true, $"ref_fake_{Guid.NewGuid():N}", null);
    }
}
