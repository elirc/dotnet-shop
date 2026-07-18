using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;

namespace NetShopifyLite.Application.Carts;

public sealed record AddCartLineCommand(Guid CartId, Guid VariantId, int Quantity) : IRequest<CartDto>;

public sealed class AddCartLineValidator : AbstractValidator<AddCartLineCommand>
{
    public AddCartLineValidator()
    {
        RuleFor(x => x.CartId).NotEmpty();
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class AddCartLineHandler(IAppDbContext db) : IRequestHandler<AddCartLineCommand, CartDto>
{
    public async Task<CartDto> Handle(AddCartLineCommand request, CancellationToken cancellationToken)
    {
        var cart = await db.Carts.Include(c => c.Lines).SingleAsync(c => c.Id == request.CartId, cancellationToken);
        var variant = await db.ProductVariants.SingleAsync(v => v.Id == request.VariantId, cancellationToken);
        var product = await db.Products.SingleAsync(p => p.Id == variant.ProductId, cancellationToken);
        cart.AddLine(variant.Id, variant.Sku, product.Title, request.Quantity, variant.Price);
        await db.SaveChangesAsync(cancellationToken);
        return cart.ToDto();
    }
}
