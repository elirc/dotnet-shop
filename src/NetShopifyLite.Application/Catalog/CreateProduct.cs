using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Application.Abstractions;
using NetShopifyLite.Domain.Catalog;
using NetShopifyLite.Domain.ValueObjects;

namespace NetShopifyLite.Application.Catalog;

public sealed record CreateProductCommand(
    string Title,
    string Slug,
    string Description,
    ProductStatus Status,
    IReadOnlyList<CreateVariantRequest> Variants) : IRequest<ProductDto>;

public sealed record CreateVariantRequest(
    string Sku,
    string Barcode,
    decimal Price,
    decimal? CompareAtPrice,
    string Currency,
    Dictionary<string, string> OptionValues);

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Slug).NotEmpty().Matches("^[a-z0-9-]+$");
        RuleFor(x => x.Variants).NotEmpty();
        RuleForEach(x => x.Variants).ChildRules(variant =>
        {
            variant.RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
            variant.RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
            variant.RuleFor(x => x.Currency).Length(3);
        });
    }
}

public sealed class CreateProductHandler(IAppDbContext db) : IRequestHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var slugExists = await db.Products.AnyAsync(p => p.Slug == request.Slug, cancellationToken);
        if (slugExists)
        {
            throw new InvalidOperationException("Product slug already exists.");
        }

        var product = new Product(request.Title, request.Slug, request.Description, request.Status);
        foreach (var variant in request.Variants)
        {
            product.AddVariant(
                variant.Sku,
                variant.Barcode,
                new Money(variant.Price, variant.Currency),
                variant.CompareAtPrice is null ? null : new Money(variant.CompareAtPrice.Value, variant.Currency),
                variant.OptionValues);
        }

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return product.ToDto();
    }
}
