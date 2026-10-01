using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Application.Abstractions;

public interface IPaymentProvider
{
    Task<PaymentIntentResult> CreatePaymentIntentAsync(string idempotencyKey, Money amount, CancellationToken cancellationToken);
    Task<RefundResult> RefundAsync(string idempotencyKey, string providerPaymentId, Money amount, CancellationToken cancellationToken);
}

public sealed record PaymentIntentResult(bool Succeeded, string ProviderPaymentId, string? FailureReason);
public sealed record RefundResult(bool Succeeded, string ProviderRefundId, string? FailureReason);
