using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop.Application.Orders;

namespace Shop.Api.Controllers;

/// <summary>08 line 58: POST /orders — cash on delivery, rate limited, guest allowed.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/orders")]
[AllowAnonymous]
public sealed class OrdersController(ISender sender) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("orders")]
    [ProducesResponseType<CreateOrderResult>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateOrderCommand(
                new OrderCustomer(request.Customer.Name, request.Customer.Phone, request.Customer.Email),
                new OrderAddress(request.Address.City, request.Address.Area, request.Address.Line),
                request.Notes,
                request.CouponCode,
                request.Items.Select(item => new OrderLineInput(item.ProductId, item.Quantity)).ToList()),
            cancellationToken);

        if (result.ErrorCode is null)
        {
            return StatusCode(
                StatusCodes.Status201Created,
                new { orderNumber = result.OrderNumber, total = result.Total, currency = result.Currency, status = result.Status });
        }

        return Problem(
            statusCode: result.ErrorCode == "stock.insufficient" ? StatusCodes.Status409Conflict : StatusCodes.Status422UnprocessableEntity,
            title: "The order could not be created.",
            extensions: new Dictionary<string, object?>
            {
                ["code"] = result.ErrorCode,
                ["unavailableProductIds"] = result.UnavailableProductIds
            });
    }

    /// <summary>08 line 59: the guest tracks by order number and phone together.</summary>
    [HttpGet("track")]
    [ProducesResponseType<TrackedOrder>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Track([FromQuery] string? orderNumber, [FromQuery] string? phone, CancellationToken cancellationToken)
    {
        var order = await sender.Send(new TrackOrderQuery(orderNumber ?? string.Empty, phone ?? string.Empty), cancellationToken);

        return order is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No order matches those details.",
                extensions: new Dictionary<string, object?> { ["code"] = "order.not_found" })
            : Ok(order);
    }
}

public sealed record CreateOrderRequest(CustomerBody Customer, AddressBody Address, string? Notes, string? CouponCode, IReadOnlyList<ItemBody> Items);

public sealed record CustomerBody(string Name, string Phone, string? Email);

public sealed record AddressBody(string City, string? Area, string Line);

public sealed record ItemBody(Guid ProductId, int Quantity);
