using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Promotions;

namespace Shop.Api.Controllers;

/// <summary>
/// 08 line 55 and the admin CRUD behind it. 08 names no permission for the coupons routes — line 84 says
/// permissions sit in brackets and this section has none — so they use settings.write, which is the
/// existing permission that covers shop configuration. If the kit wants a coupons.write of its own, this
/// is the one place to change.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
public sealed class CouponsController(ISender sender) : ControllerBase
{
    [HttpPost("coupons/validate")]
    [AllowAnonymous]
    public async Task<ActionResult<CouponValidation>> Validate([FromBody] CouponValidateRequest request, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new ValidateCouponQuery(request.Code, request.Subtotal), cancellationToken));

    [HttpGet("admin/coupons")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<IReadOnlyList<CouponView>>> List(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new AdminCouponsQuery(), cancellationToken));

    [HttpPost("admin/coupons")]
    [Authorize(Policy = "settings.write")]
    public async Task<IActionResult> Create([FromBody] CouponInput coupon, CancellationToken cancellationToken)
    {
        var created = await sender.Send(new CreateCouponCommand(coupon), cancellationToken);

        return created is null
            ? Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The coupon could not be created.",
                extensions: new Dictionary<string, object?> { ["code"] = "coupon.invalid_or_duplicate" })
            : Ok(created);
    }

    [HttpPut("admin/coupons/{id:guid}")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<CouponView>> Update(Guid id, [FromBody] CouponInput coupon, CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateCouponCommand(id, coupon), cancellationToken);

        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("admin/coupons/{id:guid}")]
    [Authorize(Policy = "settings.write")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteCouponCommand(id), cancellationToken) ? NoContent() : NotFound();
}

public sealed record CouponValidateRequest(string Code, decimal Subtotal);
