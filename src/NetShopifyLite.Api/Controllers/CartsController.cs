using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NetShopifyLite.Application.Carts;

namespace NetShopifyLite.Api.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/carts")]
public sealed class CartsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public Task<CartDto> Create(CreateCartCommand command) => mediator.Send(command);

    [HttpPost("{cartId:guid}/lines")]
    public Task<CartDto> AddLine(Guid cartId, AddCartLineRequest request) =>
        mediator.Send(new AddCartLineCommand(cartId, request.VariantId, request.Quantity));

    public sealed record AddCartLineRequest(Guid VariantId, int Quantity);
}
