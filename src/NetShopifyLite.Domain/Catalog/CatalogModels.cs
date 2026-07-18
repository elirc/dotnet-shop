using NetShopifyLite.Domain.Common;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Domain.Catalog;

public enum ProductStatus
{
    Draft = 0,
    Active = 1,
    Archived = 2
}

public sealed class Product : Entity
{
    private readonly List<ProductOption> _options = [];
    private readonly List<ProductVariant> _variants = [];
    private readonly List<ProductImage> _images = [];

    private Product() { }

    public Product(string title, string slug, string description, ProductStatus status)
    {
        Title = title.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Description = description.Trim();
        Status = status;
    }

    public string Title { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public ProductStatus Status { get; private set; }
    public IReadOnlyCollection<ProductOption> Options => _options;
    public IReadOnlyCollection<ProductVariant> Variants => _variants;
    public IReadOnlyCollection<ProductImage> Images => _images;

    public ProductVariant AddVariant(string sku, string barcode, Money price, Money? compareAtPrice, IReadOnlyDictionary<string, string> optionValues)
    {
        if (_variants.Any(v => v.Sku == sku))
        {
            throw new DomainException($"SKU '{sku}' already exists on product '{Title}'.");
        }

        var variant = new ProductVariant(Id, sku, barcode, price, compareAtPrice, optionValues);
        _variants.Add(variant);
        Touch();
        return variant;
    }

    public void Activate()
    {
        if (!_variants.Any())
        {
            throw new DomainException("A product must have at least one variant before activation.");
        }

        Status = ProductStatus.Active;
        Touch();
    }
}

public sealed class ProductOption : Entity
{
    private ProductOption() { }
    public ProductOption(Guid productId, string name, IReadOnlyList<string> values)
    {
        ProductId = productId;
        Name = name.Trim();
        Values = values.Select(v => v.Trim()).Where(v => v.Length > 0).Distinct().ToArray();
    }

    public Guid ProductId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string[] Values { get; private set; } = [];
}

public sealed class ProductVariant : Entity
{
    private ProductVariant() { }
    internal ProductVariant(Guid productId, string sku, string barcode, Money price, Money? compareAtPrice, IReadOnlyDictionary<string, string> optionValues)
    {
        ProductId = productId;
        Sku = sku.Trim();
        Barcode = barcode.Trim();
        Price = price;
        CompareAtPrice = compareAtPrice;
        OptionValues = optionValues.ToDictionary();
    }

    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Barcode { get; private set; } = string.Empty;
    public Money Price { get; private set; } = Money.Zero("USD");
    public Money? CompareAtPrice { get; private set; }
    public Dictionary<string, string> OptionValues { get; private set; } = [];
}

public sealed class ProductImage : Entity
{
    private ProductImage() { }
    public ProductImage(Guid productId, string url, string altText, int position)
    {
        ProductId = productId;
        Url = url;
        AltText = altText;
        Position = position;
    }

    public Guid ProductId { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public string AltText { get; private set; } = string.Empty;
    public int Position { get; private set; }
}

public enum CollectionType
{
    Manual = 0,
    RuleBased = 1
}

public sealed class Collection : Entity
{
    private Collection() { }
    public Collection(string title, string handle, CollectionType type, string? ruleExpression)
    {
        Title = title;
        Handle = handle;
        Type = type;
        RuleExpression = ruleExpression;
    }

    public string Title { get; private set; } = string.Empty;
    public string Handle { get; private set; } = string.Empty;
    public CollectionType Type { get; private set; }
    public string? RuleExpression { get; private set; }
}
