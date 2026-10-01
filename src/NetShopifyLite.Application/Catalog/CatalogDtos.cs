using NetShopifyLite.Domain.Catalog;

namespace NetShopifyLite.Application.Catalog;

public sealed record MoneyDto(decimal Amount, string Currency);
public sealed record ProductVariantDto(Guid Id, string Sku, string Barcode, MoneyDto Price, MoneyDto? CompareAtPrice, Dictionary<string, string> OptionValues);
public sealed record ProductDto(Guid Id, string Title, string Slug, string Description, ProductStatus Status, IReadOnlyList<ProductVariantDto> Variants);

public static class CatalogMappings
{
    public static ProductDto ToDto(this Product product) =>
        new(
            product.Id,
            product.Title,
            product.Slug,
            product.Description,
            product.Status,
            product.Variants
                .Select(v => new ProductVariantDto(
                    v.Id,
                    v.Sku,
                    v.Barcode,
                    new MoneyDto(v.Price.Amount, v.Price.Currency),
                    v.CompareAtPrice is null ? null : new MoneyDto(v.CompareAtPrice.Amount, v.CompareAtPrice.Currency),
                    v.OptionValues))
                .ToList());
}
