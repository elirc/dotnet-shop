using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Application.Common;
using NetShopifyLite.Domain.Catalog;

namespace NetShopifyLite.Application.Catalog;

public sealed record ListProductsQuery(int Page = 1, int PageSize = 20, string? Search = null, ProductStatus? Status = null, string Sort = "title")
    : IRequest<PagedResult<ProductDto>>;

public sealed class ListProductsHandler(IAppDbContext db) : IRequestHandler<ListProductsQuery, PagedResult<ProductDto>>
{
    public async Task<PagedResult<ProductDto>> Handle(ListProductsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Products.Include(p => p.Variants).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(p => p.Title.Contains(request.Search) || p.Slug.Contains(request.Search));
        }

        if (request.Status is not null)
        {
            query = query.Where(p => p.Status == request.Status);
        }

        query = request.Sort switch
        {
            "-created" => query.OrderByDescending(p => p.CreatedAt),
            "created" => query.OrderBy(p => p.CreatedAt),
            "-title" => query.OrderByDescending(p => p.Title),
            _ => query.OrderBy(p => p.Title)
        };

        var total = await query.CountAsync(cancellationToken);
        var products = await query
            .Skip((Math.Max(1, request.Page) - 1) * request.PageSize)
            .Take(Math.Clamp(request.PageSize, 1, 100))
            .ToListAsync(cancellationToken);
        var items = products.Select(p => p.ToDto()).ToList();

        return new PagedResult<ProductDto>(items, request.Page, request.PageSize, total);
    }
}
