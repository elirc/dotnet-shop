using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Domain.Catalog;
using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.Customers;
using NetShopifyLite.Domain.Inventory;
using NetShopifyLite.Domain.Sales;
using NetShopifyLite.Domain.ValueObjects;
using NetShopifyLite.Infrastructure.Security;

namespace NetShopifyLite.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<InventoryLevel> InventoryLevels => Set<InventoryLevel>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<DiscountCode> DiscountCodes => Set<DiscountCode>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureCatalog(modelBuilder);
        ConfigureInventory(modelBuilder);
        ConfigureSales(modelBuilder);
        ConfigureSecurity(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)).ToList())
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(CreateSoftDeleteFilter(entityType.ClrType));
            modelBuilder.Entity(entityType.ClrType).Property<uint>("xmin").IsRowVersion();
        }
    }

    private static System.Linq.Expressions.LambdaExpression CreateSoftDeleteFilter(Type type)
    {
        var parameter = System.Linq.Expressions.Expression.Parameter(type, "e");
        var property = System.Linq.Expressions.Expression.Property(parameter, nameof(Entity.IsDeleted));
        var body = System.Linq.Expressions.Expression.Equal(property, System.Linq.Expressions.Expression.Constant(false));
        return System.Linq.Expressions.Expression.Lambda(body, parameter);
    }

    private static void ConfigureCatalog(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.Property(x => x.Title).HasMaxLength(180);
            entity.HasMany(x => x.Variants).WithOne().HasForeignKey(x => x.ProductId);
            entity.HasMany(x => x.Options).WithOne().HasForeignKey(x => x.ProductId);
            entity.HasMany(x => x.Images).WithOne().HasForeignKey(x => x.ProductId);
            entity.Navigation(x => x.Variants).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Options).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Images).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ProductVariant>(entity =>
        {
            entity.HasIndex(x => x.Sku).IsUnique();
            entity.OwnsOne(x => x.Price, money =>
            {
                money.Property(x => x.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
                money.Property(x => x.Currency).HasColumnName("PriceCurrency").HasMaxLength(3);
            });
            entity.OwnsOne(x => x.CompareAtPrice, money =>
            {
                money.Property(x => x.Amount).HasColumnName("CompareAtAmount").HasPrecision(18, 2);
                money.Property(x => x.Currency).HasColumnName("CompareAtCurrency").HasMaxLength(3);
            });
            entity.Property(x => x.OptionValues)
                .HasConversion(
                    value => JsonSerializer.Serialize(value, JsonSerializerOptions.Default),
                    value => JsonSerializer.Deserialize<Dictionary<string, string>>(value, JsonSerializerOptions.Default) ?? new())
                .Metadata.SetValueComparer(new ValueComparer<Dictionary<string, string>>(
                    (left, right) => JsonSerializer.Serialize(left, JsonSerializerOptions.Default) == JsonSerializer.Serialize(right, JsonSerializerOptions.Default),
                    value => JsonSerializer.Serialize(value, JsonSerializerOptions.Default).GetHashCode(),
                    value => JsonSerializer.Deserialize<Dictionary<string, string>>(JsonSerializer.Serialize(value, JsonSerializerOptions.Default), JsonSerializerOptions.Default) ?? new()));
        });

        modelBuilder.Entity<Collection>().HasIndex(x => x.Handle).IsUnique();
    }

    private static void ConfigureInventory(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryLevel>(entity =>
        {
            entity.HasIndex(x => new { x.VariantId, x.LocationId }).IsUnique();
            entity.HasMany(x => x.Adjustments).WithOne().HasForeignKey(x => x.InventoryLevelId);
            entity.Navigation(x => x.Adjustments).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }

    private static void ConfigureSales(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.CartId);
            entity.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        modelBuilder.Entity<CartLine>().OwnsOne(x => x.PriceSnapshot, OwnMoney<CartLine>("Price"));

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey("OrderId");
            entity.HasMany(x => x.Payments).WithOne().HasForeignKey(x => x.OrderId);
            entity.HasMany(x => x.Refunds).WithOne().HasForeignKey(x => x.OrderId);
            entity.HasMany(x => x.Fulfillments).WithOne().HasForeignKey(x => x.OrderId);
            entity.HasMany(x => x.Timeline).WithOne().HasForeignKey(x => x.OrderId);
            entity.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Payments).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Refunds).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Fulfillments).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Timeline).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.OwnsOne(x => x.Subtotal, OwnMoney<Order>("Subtotal"));
            entity.OwnsOne(x => x.DiscountTotal, OwnMoney<Order>("Discount"));
            entity.OwnsOne(x => x.Total, OwnMoney<Order>("Total"));
        });
        modelBuilder.Entity<OrderLine>().OwnsOne(x => x.UnitPrice, OwnMoney<OrderLine>("UnitPrice"));
        modelBuilder.Entity<OrderLine>().OwnsOne(x => x.LineTotal, OwnMoney<OrderLine>("LineTotal"));
        modelBuilder.Entity<Payment>().OwnsOne(x => x.Amount, OwnMoney<Payment>("Amount"));
        modelBuilder.Entity<Refund>(entity =>
        {
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.RefundId);
            entity.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.OwnsOne(x => x.Total, OwnMoney<Refund>("Total"));
        });
        modelBuilder.Entity<RefundLine>().OwnsOne(x => x.Amount, OwnMoney<RefundLine>("Amount"));
        modelBuilder.Entity<DiscountCode>().OwnsOne(x => x.MinimumSpend, OwnMoney<DiscountCode>("MinimumSpend"));
        modelBuilder.Entity<Customer>().OwnsOne(x => x.LifetimeValue, OwnMoney<Customer>("LifetimeValue"));
        modelBuilder.Entity<IdempotencyRecord>().Property(x => x.RequestFingerprint).HasMaxLength(64);
        modelBuilder.Entity<IdempotencyRecord>().HasIndex(x => new { x.Key, x.Endpoint }).IsUnique();
    }

    private static Action<Microsoft.EntityFrameworkCore.Metadata.Builders.OwnedNavigationBuilder<TEntity, Money>> OwnMoney<TEntity>(string prefix)
        where TEntity : class =>
        owned =>
        {
            owned.Property(x => x.Amount).HasColumnName($"{prefix}Amount").HasPrecision(18, 2);
            owned.Property(x => x.Currency).HasColumnName($"{prefix}Currency").HasMaxLength(3);
        };

    private static void ConfigureSecurity(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Email).HasMaxLength(256);
        });
        modelBuilder.Entity<RefreshToken>().HasIndex(x => x.TokenHash).IsUnique();
    }
}
