using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.Inventory;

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
        RuleForEach(x => x.Lines).NotNull().ChildRules(line => {
            line.RuleFor(x => x.OrderLineId).NotEmpty();
            line.RuleFor(x => x.Quantity).GreaterThan(0);
        });
    }
}

public sealed class RefundOrderHandler(IAppDbContext db, IPaymentProvider payments) : IRequestHandler<RefundOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(RefundOrderCommand request, CancellationToken cancellationToken)
    {
        await new RefundOrderValidator().ValidateAndThrowAsync(request, cancellationToken);
        if (request.Lines.Select(line => line.OrderLineId).Distinct().Count() != request.Lines.Count)
            throw new DomainException("Refund line IDs must be unique.");
        var fingerprint = RequestIdentity.Fingerprint(new {
            request.OrderId, request.Restock,
            Lines = request.Lines.OrderBy(line => line.OrderLineId).Select(line => new { line.OrderLineId, line.Quantity }).ToArray()
        });
        var existing = await db.IdempotencyRecords.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == request.IdempotencyKey && x.Endpoint == $"orders/{request.OrderId}/refunds", cancellationToken);
        if (existing is not null)
        {
            RequestIdentity.RequireMatch(existing, fingerprint);
            return (await LoadOrder(existing.ResourceId, cancellationToken)).ToDto();
        }

        var order = await LoadOrder(request.OrderId, cancellationToken);
        var quantities = request.Lines.ToDictionary(x => x.OrderLineId, x => x.Quantity);
        var plan = order.PreflightRefund(quantities);
        var restocks = new List<(InventoryLevel Inventory, int Quantity)>();
        if (request.Restock)
        {
            foreach (var group in plan.Lines.GroupBy(line => line.VariantId))
            {
                var quantity = group.Sum(line => line.Quantity);
                var inventory = await db.InventoryLevels.OrderBy(level => level.Id)
                    .FirstOrDefaultAsync(level => level.VariantId == group.Key, cancellationToken)
                    ?? throw new DomainException("Restock inventory target is missing.");
                inventory.ValidateRestock(quantity);
                restocks.Add((inventory, quantity));
            }
        }

        var payment = order.Payments.LastOrDefault(p => p.Status == Domain.Sales.PaymentStatus.Succeeded)
            ?? throw new InvalidOperationException("No successful payment found.");
        var providerRefund = await payments.RefundAsync(request.IdempotencyKey, payment.ProviderPaymentId, plan.Total, cancellationToken);
        if (!providerRefund.Succeeded)
        {
            throw new InvalidOperationException(providerRefund.FailureReason ?? "Refund failed.");
        }

        order.Refund(quantities, request.Restock, providerRefund.ProviderRefundId);
        foreach (var (inventory, quantity) in restocks) inventory.Restock(quantity, "refund");

        db.IdempotencyRecords.Add(new IdempotencyRecord { Key = request.IdempotencyKey, Endpoint = $"orders/{request.OrderId}/refunds", ResourceId = order.Id, RequestFingerprint = fingerprint });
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
