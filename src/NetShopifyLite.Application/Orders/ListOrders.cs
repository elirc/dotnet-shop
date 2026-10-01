using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Application.Common;
using NetShopifyLite.Domain.Sales;

namespace NetShopifyLite.Application.Orders;

public sealed record ListOrdersQuery(int Page = 1, int PageSize = 20, OrderStatus? Status = null, string Sort = "-created") : IRequest<PagedResult<OrderDto>>;

public sealed class ListOrdersHandler(IAppDbContext db) : IRequestHandler<ListOrdersQuery, PagedResult<OrderDto>>
{
    public async Task<PagedResult<OrderDto>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        var query = db.Orders.Include(o => o.Lines).Include(o => o.Timeline).AsNoTracking();
        if (request.Status is not null) query = query.Where(o => o.Status == request.Status);

        query = request.Sort == "created"
            ? query.OrderBy(o => o.CreatedAt)
            : query.OrderByDescending(o => o.CreatedAt);

        var total = await query.CountAsync(cancellationToken);
        var orders = await query
            .Skip((Math.Max(1, request.Page) - 1) * request.PageSize)
            .Take(Math.Clamp(request.PageSize, 1, 100))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderDto>(orders.Select(o => o.ToDto()).ToList(), request.Page, request.PageSize, total);
    }
}
