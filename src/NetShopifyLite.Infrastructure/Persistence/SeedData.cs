using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Domain.Catalog;
using NetShopifyLite.Domain.Customers;
using NetShopifyLite.Domain.Inventory;
using NetShopifyLite.Domain.Sales;
using NetShopifyLite.Domain.ValueObjects;
using NetShopifyLite.Infrastructure.Security;

namespace NetShopifyLite.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        if (!await db.UserAccounts.AnyAsync(cancellationToken))
        {
            var admin = new UserAccount { Email = "admin@netshop.local", Role = "Admin" };
            admin.PasswordHash = new PasswordHasher<UserAccount>().HashPassword(admin, "Passw0rd!");
            db.UserAccounts.Add(admin);
        }

        if (await db.Products.AnyAsync(cancellationToken))
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var location = new Location("Main warehouse");
        var tee = new Product("Everyday Tee", "everyday-tee", "Soft cotton tee in classic colors.", ProductStatus.Active);
        var teeVariant = tee.AddVariant("TEE-BLK-M", "100000000001", new Money(24.00m, "USD"), new Money(30.00m, "USD"), new Dictionary<string, string> { ["Size"] = "M", ["Color"] = "Black" });
        var mug = new Product("Ceramic Mug", "ceramic-mug", "Durable diner-style mug.", ProductStatus.Active);
        var mugVariant = mug.AddVariant("MUG-WHT-12", "100000000002", new Money(14.00m, "USD"), null, new Dictionary<string, string> { ["Color"] = "White" });
        var customer = new Customer("casey@example.com", "Casey", "Morgan");
        var cart = new Cart(customer.Id, string.Empty, DateTimeOffset.UtcNow.AddDays(7));
        cart.AddLine(teeVariant.Id, teeVariant.Sku, tee.Title, 2, teeVariant.Price);
        cart.AddLine(mugVariant.Id, mugVariant.Sku, mug.Title, 1, mugVariant.Price);

        db.Locations.Add(location);
        db.Products.AddRange(tee, mug);
        db.InventoryLevels.AddRange(
            new InventoryLevel(teeVariant.Id, location.Id, 20),
            new InventoryLevel(mugVariant.Id, location.Id, 3));
        db.Customers.Add(customer);
        db.Carts.Add(cart);
        db.DiscountCodes.Add(new DiscountCode("WELCOME10", DiscountType.Percentage, 10m, new Money(20m, "USD"), 100, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddMonths(3)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
