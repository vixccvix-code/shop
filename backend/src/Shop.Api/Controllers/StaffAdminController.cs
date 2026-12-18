using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Common.Interfaces;
using Shop.Application.Staff;

namespace Shop.Api.Controllers;

/// <summary>T505: the staff accounts and the permission matrix behind them. Admin only, by the users.write permission.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
[Authorize(Policy = "users.write")]
public sealed class StaffAdminController(ISender sender) : ControllerBase
{
    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<StaffUserRow>>> Users(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new StaffUsersQuery(), cancellationToken));

    [HttpPost("users")]
    public async Task<IActionResult> Create([FromBody] CreateStaffBody body, CancellationToken cancellationToken)
    {
        var created = await sender.Send(new CreateStaffUserCommand(body.Name, body.Email, body.Password, body.RoleId), cancellationToken);

        return created is null
            ? Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The account could not be created.",
                extensions: new Dictionary<string, object?> { ["code"] = "user.invalid_or_duplicate" })
            : Ok(created);
    }

    [HttpPut("users/{id:guid}")]
    public async Task<ActionResult<StaffUserRow>> Update(Guid id, [FromBody] UpdateStaffBody body, CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateStaffUserCommand(id, body.Name, body.RoleId, body.IsActive), cancellationToken);

        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("users/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteStaffUserCommand(id), cancellationToken) ? NoContent() : NotFound();

    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<RoleRow>>> Roles(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new RolesQuery(), cancellationToken));

    [HttpPut("roles/{id:guid}/permissions")]
    public async Task<ActionResult<RoleRow>> SetPermissions(Guid id, [FromBody] PermissionsBody body, CancellationToken cancellationToken)
    {
        var role = await sender.Send(new SetRolePermissionsCommand(id, body.Permissions ?? []), cancellationToken);

        return role is null ? NotFound() : Ok(role);
    }

    [HttpGet("permissions")]
    public async Task<ActionResult<IReadOnlyList<string>>> Permissions(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new PermissionsQuery(), cancellationToken));
}

public sealed record CreateStaffBody(string Name, string Email, string Password, Guid RoleId);

public sealed record UpdateStaffBody(string Name, Guid RoleId, bool IsActive);

public sealed record PermissionsBody(IReadOnlyCollection<string>? Permissions);
