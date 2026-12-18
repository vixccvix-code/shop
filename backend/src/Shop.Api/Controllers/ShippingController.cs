using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Shipping;

namespace Shop.Api.Controllers;

/// <summary>08 lines 56-57: the public shipping reads, and the admin CRUD behind them.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
public sealed class ShippingController(ISender sender) : ControllerBase
{
    [HttpGet("shipping/quote")]
    [AllowAnonymous]
    public async Task<ActionResult<ShippingQuote>> Quote(
        [FromQuery] string city,
        [FromQuery] string? area,
        [FromQuery] decimal subtotal,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetShippingQuoteQuery(city, area, subtotal), cancellationToken));

    [HttpGet("shipping/zones")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ShippingZoneView>>> Zones(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetShippingZonesQuery(), cancellationToken));

    [HttpGet("admin/shipping-zones")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<IReadOnlyList<ShippingZoneView>>> AdminZones(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetShippingZonesQuery(), cancellationToken));

    [HttpPost("admin/shipping-zones")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<ShippingZoneView>> Create([FromBody] ShippingZoneInput zone, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new CreateShippingZoneCommand(zone), cancellationToken));

    [HttpPut("admin/shipping-zones/{id:guid}")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<ShippingZoneView>> Update(Guid id, [FromBody] ShippingZoneInput zone, CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateShippingZoneCommand(id, zone), cancellationToken);

        return updated is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "No such zone.", extensions: new Dictionary<string, object?> { ["code"] = "zone.not_found" })
            : Ok(updated);
    }

    [HttpDelete("admin/shipping-zones/{id:guid}")]
    [Authorize(Policy = "settings.write")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteShippingZoneCommand(id), cancellationToken) ? NoContent() : NotFound();
}
