using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.Sales;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Application.Orders;

public sealed record CheckoutCommand(Guid CartId, Guid CustomerId, string Email, string? DiscountCode, string IdempotencyKey, string PaymentScenario = "success")
    : IRequest<OrderDto>;

public sealed class CheckoutValidator : AbstractValidator<CheckoutCommand>
{
    public CheckoutValidator()
    {
        RuleFor(x => x.CartId).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(120);
    }
}

public sealed class CheckoutHandler(IAppDbContext db, IPaymentProvider payments) : IRequestHandler<CheckoutCommand, OrderDto>
{
    public async Task<OrderDto> Handle(CheckoutCommand request, CancellationToken cancellationToken)
    {
        var existing = await db.IdempotencyRecords.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Key == request.IdempotencyKey && x.Endpoint == "checkout", cancellationToken);
        if (existing is not null)
        {
            var existingOrder = await LoadOrder(existing.ResourceId, cancellationToken);
            return existingOrder.ToDto();
        }

        var cart = await db.Carts.Include(c => c.Lines)
            .SingleOrDefaultAsync(c => c.Id == request.CartId, cancellationToken)
            ?? throw new InvalidOperationException("Cart not found.");

        if (!cart.Lines.Any())
        {
            throw new DomainException("Cannot checkout an empty cart.");
        }

        var currency = cart.Lines.First().PriceSnapshot.Currency;
        var subtotal = cart.Lines
            .Select(l => l.PriceSnapshot.Multiply(l.Quantity))
            .Aggregate(Money.Zero(currency), (sum, next) => sum.Add(next));

        var discount = Money.Zero(currency);
        DiscountCode? discountCode = null;
        if (!string.IsNullOrWhiteSpace(request.DiscountCode))
        {
            discountCode = await db.DiscountCodes.SingleOrDefaultAsync(d => d.Code == request.DiscountCode.ToUpper(), cancellationToken);
            discount = discountCode?.Calculate(subtotal, DateTimeOffset.UtcNow) ?? Money.Zero(currency);
        }

        foreach (var line in cart.Lines)
        {
            var inventory = await db.InventoryLevels.FirstOrDefaultAsync(i => i.VariantId == line.VariantId, cancellationToken)
                ?? throw new DomainException($"No inventory level found for SKU {line.Sku}.");
            inventory.Reserve(line.Quantity);
        }

        var drafts = cart.Lines.Select(l => new OrderLineDraft(l.VariantId, l.Sku, l.Title, l.Quantity, l.PriceSnapshot));
        var order = Order.Create(request.CustomerId, request.Email, currency, drafts, discountCode?.Code, discount);

        var payment = await payments.CreatePaymentIntentAsync(request.IdempotencyKey, order.Total, cancellationToken);
        if (payment.Succeeded)
        {
            order.MarkPaymentSucceeded(payment.ProviderPaymentId, order.Total);
            discountCode?.MarkUsed();
        }
        else
        {
            foreach (var line in cart.Lines)
            {
                var inventory = await db.InventoryLevels.FirstAsync(i => i.VariantId == line.VariantId, cancellationToken);
                inventory.ReleaseReserved(line.Quantity);
            }

            order.MarkPaymentFailed(payment.FailureReason ?? "Payment failed.");
        }

        db.Orders.Add(order);
        db.IdempotencyRecords.Add(new IdempotencyRecord { Key = request.IdempotencyKey, Endpoint = "checkout", ResourceId = order.Id });
        await db.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    private async Task<Order> LoadOrder(Guid id, CancellationToken cancellationToken) =>
        await db.Orders
            .Include(o => o.Lines)
            .Include(o => o.Timeline)
            .SingleAsync(o => o.Id == id, cancellationToken);
}
