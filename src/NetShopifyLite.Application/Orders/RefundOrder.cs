using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;

namespace NetShopifyLite.Application.Orders;

public sealed record RefundOrderCommand(Guid OrderId, IReadOnlyList<RefundLineRequest> Lines, bool Restock, string IdempotencyKey) : IRequest<OrderDto>;
public sealed record RefundLineRequest(Guid OrderLineId, int Quantity);

public sealed class RefundOrderValidator : AbstractValidator<RefundOrderCommand>
{
    public RefundOrderValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line => line.RuleFor(x => x.Quantity).GreaterThan(0));
    }
}

public sealed class RefundOrderHandler(IAppDbContext db, IPaymentProvider payments) : IRequestHandler<RefundOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(RefundOrderCommand request, CancellationToken cancellationToken)
    {
        var existing = await db.IdempotencyRecords.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == request.IdempotencyKey && x.Endpoint == $"orders/{request.OrderId}/refunds", cancellationToken);
        if (existing is not null)
        {
            return (await LoadOrder(request.OrderId, cancellationToken)).ToDto();
        }

        var order = await LoadOrder(request.OrderId, cancellationToken);
        var quantities = request.Lines.ToDictionary(x => x.OrderLineId, x => x.Quantity);
        var amount = request.Lines
            .Select(line => order.Lines.Single(l => l.Id == line.OrderLineId).UnitPrice.Multiply(line.Quantity))
            .Aggregate(NetShopifyLite.Domain.ValueObjects.Money.Zero(order.Currency), (sum, next) => sum.Add(next));

        var payment = order.Payments.LastOrDefault(p => p.Status == Domain.Sales.PaymentStatus.Succeeded)
            ?? throw new InvalidOperationException("No successful payment found.");
        var providerRefund = await payments.RefundAsync(request.IdempotencyKey, payment.ProviderPaymentId, amount, cancellationToken);
        if (!providerRefund.Succeeded)
        {
            throw new InvalidOperationException(providerRefund.FailureReason ?? "Refund failed.");
        }

        var refund = order.Refund(quantities, request.Restock, providerRefund.ProviderRefundId);
        if (refund.Restock)
        {
            foreach (var refundLine in refund.Lines)
            {
                var inventory = await db.InventoryLevels.FirstOrDefaultAsync(i => i.VariantId == refundLine.VariantId, cancellationToken);
                inventory?.Restock(refundLine.Quantity, "refund");
            }
        }

        db.IdempotencyRecords.Add(new IdempotencyRecord { Key = request.IdempotencyKey, Endpoint = $"orders/{request.OrderId}/refunds", ResourceId = order.Id });
        await db.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    private async Task<Domain.Sales.Order> LoadOrder(Guid id, CancellationToken cancellationToken) =>
        await db.Orders
            .Include(o => o.Lines)
            .Include(o => o.Payments)
            .Include(o => o.Refunds).ThenInclude(r => r.Lines)
            .Include(o => o.Timeline)
            .SingleAsync(o => o.Id == id, cancellationToken);
}
