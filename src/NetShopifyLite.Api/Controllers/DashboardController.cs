using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetShopifyLite.Application.Dashboard;

namespace NetShopifyLite.Api.Controllers;

[ApiController]
[ApiVersion(1)]
[Authorize(Policy = "AdminOnly")]
[Route("api/v{version:apiVersion}/dashboard")]
public sealed class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public Task<DashboardDto> Get([FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-30);
        return mediator.Send(new DashboardQuery(start, end));
    }
}
