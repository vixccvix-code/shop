using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Orders;

namespace Shop.Api.Controllers;

/// <summary>08's admin orders section: the list, the detail and the status change.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/orders")]
public sealed class AdminOrdersController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "orders.read")]
    public async Task<ActionResult<IReadOnlyList<AdminOrderListItem>>> List(
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await sender.Send(new AdminOrdersQuery(status, q, from, to, page, pageSize), cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "orders.read")]
    public async Task<ActionResult<AdminOrderDetail>> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await sender.Send(new AdminOrderQuery(id), cancellationToken);

        return order is null ? NotFound() : Ok(order);
    }

    /// <summary>
    /// 08's status rules with their consequences: a cancel puts the stock back, a delivery raises
    /// sales_count and a return lowers it. A move the rules forbid is a 409 with the reason.
    /// </summary>
    [HttpPost("{id:guid}/status")]
    [Authorize(Policy = "orders.manage")]
    public async Task<ActionResult<AdminOrderDetail>> ChangeStatus(Guid id, [FromBody] ChangeStatusBody body, CancellationToken cancellationToken)
    {
        var order = await sender.Send(new ChangeOrderStatusCommand(id, body.Status, body.Note), cancellationToken);

        return order is null
            ? Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "That status change is not allowed.",
                extensions: new Dictionary<string, object?> { ["code"] = "order.status_transition" })
            : Ok(order);
    }
}

public sealed record ChangeStatusBody(string Status, string? Note);
