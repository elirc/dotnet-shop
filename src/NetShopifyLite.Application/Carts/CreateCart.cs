using MediatR;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Domain.Sales;

namespace NetShopifyLite.Application.Carts;

public sealed record CreateCartCommand(Guid? CustomerId, string GuestKey) : IRequest<CartDto>;

public sealed class CreateCartHandler(IAppDbContext db) : IRequestHandler<CreateCartCommand, CartDto>
{
    public async Task<CartDto> Handle(CreateCartCommand request, CancellationToken cancellationToken)
    {
        var cart = new Cart(request.CustomerId, request.GuestKey, DateTimeOffset.UtcNow.AddDays(14));
        db.Carts.Add(cart);
        await db.SaveChangesAsync(cancellationToken);
        return cart.ToDto();
    }
}
