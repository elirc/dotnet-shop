using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetShopifyLite.Application.Catalog;
using NetShopifyLite.Domain.Catalog;

namespace NetShopifyLite.Api.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/products")]
public sealed class ProductsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public Task<Application.Common.PagedResult<ProductDto>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] ProductStatus? status = null, [FromQuery] string sort = "title") =>
        mediator.Send(new ListProductsQuery(page, pageSize, search, status, sort));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ProductDto>> Create(CreateProductCommand command)
    {
        var product = await mediator.Send(command);
        return CreatedAtAction(nameof(List), new { id = product.Id }, product);
    }
}
