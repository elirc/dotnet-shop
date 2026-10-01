using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetShopifyLite.Application.Orders;
using NetShopifyLite.Domain.Sales;

namespace NetShopifyLite.Api.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/orders")]
public sealed class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    public Task<Application.Common.PagedResult<OrderDto>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] OrderStatus? status = null, [FromQuery] string sort = "-created") =>
        mediator.Send(new ListOrdersQuery(page, pageSize, status, sort));

    [HttpPost("checkout")]
    public Task<OrderDto> Checkout(CheckoutCommand command) => mediator.Send(command);

    [HttpPost("{orderId:guid}/refunds")]
    [Authorize(Policy = "AdminOnly")]
    public Task<OrderDto> Refund(Guid orderId, RefundRequest request) =>
        mediator.Send(new RefundOrderCommand(orderId, request.Lines, request.Restock, request.IdempotencyKey));

    public sealed record RefundRequest(IReadOnlyList<RefundLineRequest> Lines, bool Restock, string IdempotencyKey);
}
