using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Domain.Sales;

namespace NetShopifyLite.Application.Dashboard;

public sealed record DashboardQuery(DateOnly From, DateOnly To) : IRequest<DashboardDto>;
public sealed record SalesPointDto(DateOnly Date, decimal Sales);
public sealed record StatusCountDto(string Status, int Count);
public sealed record TopProductDto(string Sku, string Title, int Units);
public sealed record LowStockDto(Guid VariantId, string Sku, int Available);
public sealed record DashboardDto(IReadOnlyList<SalesPointDto> Sales, IReadOnlyList<StatusCountDto> OrdersByStatus, IReadOnlyList<TopProductDto> TopProducts, IReadOnlyList<LowStockDto> LowStock);

public sealed class DashboardHandler(IAppDbContext db) : IRequestHandler<DashboardQuery, DashboardDto>
{
    public async Task<DashboardDto> Handle(DashboardQuery request, CancellationToken cancellationToken)
    {
        var from = new DateTimeOffset(request.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var to = new DateTimeOffset(request.To.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));

        var orders = await db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .Where(o => o.CreatedAt >= from && o.CreatedAt <= to && o.FinancialStatus != FinancialStatus.Failed)
            .ToListAsync(cancellationToken);

        var sales = orders
            .GroupBy(o => DateOnly.FromDateTime(o.CreatedAt.UtcDateTime))
            .OrderBy(g => g.Key)
            .Select(g => new SalesPointDto(g.Key, g.Sum(o => o.Total.Amount)))
            .ToList();

        var byStatus = orders
            .GroupBy(o => o.Status.ToString())
            .Select(g => new StatusCountDto(g.Key, g.Count()))
            .OrderBy(x => x.Status)
            .ToList();

        var topProducts = orders
            .SelectMany(o => o.Lines)
            .GroupBy(l => new { l.Sku, l.Title })
            .Select(g => new TopProductDto(g.Key.Sku, g.Key.Title, g.Sum(l => l.Quantity)))
            .OrderByDescending(x => x.Units)
            .Take(10)
            .ToList();

        var lowStock = await db.InventoryLevels
            .Where(i => i.Available <= 5)
            .Join(db.ProductVariants, i => i.VariantId, v => v.Id, (i, v) => new LowStockDto(v.Id, v.Sku, i.Available))
            .Take(20)
            .ToListAsync(cancellationToken);

        return new DashboardDto(sales, byStatus, topProducts, lowStock);
    }
}
