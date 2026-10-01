using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Domain.Catalog;
using NetShopifyLite.Domain.Customers;
using NetShopifyLite.Domain.Inventory;
using NetShopifyLite.Domain.Sales;

namespace NetShopifyLite.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Product> Products { get; }
    DbSet<ProductVariant> ProductVariants { get; }
    DbSet<Collection> Collections { get; }
    DbSet<Location> Locations { get; }
    DbSet<InventoryLevel> InventoryLevels { get; }
    DbSet<Cart> Carts { get; }
    DbSet<Order> Orders { get; }
    DbSet<DiscountCode> DiscountCodes { get; }
    DbSet<Customer> Customers { get; }
    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
