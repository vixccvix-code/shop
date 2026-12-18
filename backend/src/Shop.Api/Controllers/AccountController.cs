using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Account;
using Shop.Application.Orders;

namespace Shop.Api.Controllers;

/// <summary>08's account section: everything here is the signed-in customer's own data.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/me")]
[Authorize(Policy = "customer")]
public sealed class AccountController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProfileView>> Profile(CancellationToken cancellationToken)
    {
        var profile = await sender.Send(new ProfileQuery(), cancellationToken);

        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut]
    public async Task<ActionResult<ProfileView>> UpdateProfile([FromBody] UpdateProfileBody body, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateProfileCommand(body.Email, body.Phone), cancellationToken);

        if (result.Profile is not null)
        {
            return Ok(result.Profile);
        }

        return result.ErrorCode == "profile.phone_taken"
            ? Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "That phone number is already on another account.",
                extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode })
            : NotFound();
    }

    [HttpGet("addresses")]
    public async Task<ActionResult<IReadOnlyList<AddressView>>> Addresses(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new MyAddressesQuery(), cancellationToken));

    [HttpPost("addresses")]
    public async Task<ActionResult<AddressView>> CreateAddress([FromBody] AddressInput address, CancellationToken cancellationToken)
    {
        var created = await sender.Send(new CreateAddressCommand(address), cancellationToken);

        return created is null ? BadRequest() : Ok(created);
    }

    [HttpPut("addresses/{id:guid}")]
    public async Task<ActionResult<AddressView>> UpdateAddress(Guid id, [FromBody] AddressInput address, CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateAddressCommand(id, address), cancellationToken);

        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("addresses/{id:guid}")]
    public async Task<IActionResult> DeleteAddress(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteAddressCommand(id), cancellationToken) ? NoContent() : NotFound();

    [HttpGet("orders")]
    public async Task<ActionResult<IReadOnlyList<MyOrderView>>> Orders(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new MyOrdersQuery(), cancellationToken));

    [HttpGet("orders/{orderNumber}")]
    public async Task<ActionResult<TrackedOrder>> Order(string orderNumber, CancellationToken cancellationToken)
    {
        var order = await sender.Send(new MyOrderQuery(orderNumber), cancellationToken);

        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet("wishlist")]
    public async Task<ActionResult<IReadOnlyList<WishlistItemView>>> Wishlist(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new MyWishlistQuery(), cancellationToken));

    [HttpPut("wishlist/{productId:guid}")]
    public async Task<IActionResult> AddToWishlist(Guid productId, CancellationToken cancellationToken) =>
        await sender.Send(new AddWishlistCommand(productId), cancellationToken) ? NoContent() : Unauthorized();

    [HttpDelete("wishlist/{productId:guid}")]
    public async Task<IActionResult> RemoveFromWishlist(Guid productId, CancellationToken cancellationToken) =>
        await sender.Send(new RemoveWishlistCommand(productId), cancellationToken) ? NoContent() : Unauthorized();
}

public sealed record UpdateProfileBody(string? Email, string? Phone);
