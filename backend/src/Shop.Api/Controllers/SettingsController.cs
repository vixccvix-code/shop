using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Identity;

namespace Shop.Api.Controllers;

/// <summary>11 §6: the public settings the storefront reads, and the admin routes that write them.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
public sealed class SettingsController(ISender sender) : ControllerBase
{
    [HttpGet("settings/public")]
    [AllowAnonymous]
    [ProducesResponseType<PublicSettings>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicSettings>> Public(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetPublicSettingsQuery(), cancellationToken));

    [HttpGet("admin/settings")]
    [Authorize(Policy = "settings.write")]
    [ProducesResponseType<AdminSettings>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminSettings>> Admin(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetAdminSettingsQuery(), cancellationToken));

    [HttpPut("admin/settings/identity")]
    [Authorize(Policy = "settings.write")]
    [ProducesResponseType<AdminIdentity>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update([FromBody] UpdateStoreIdentityInput identity, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateStoreIdentityCommand(identity), cancellationToken);

        if (result.Identity is not null)
        {
            return Ok(result.Identity);
        }

        // 11 §4.2: a colour that fails the gate is a 422 that carries the rules and the suggestion.
        var extensions = new Dictionary<string, object?> { ["code"] = result.ErrorCode };

        if (result.Contrast is not null)
        {
            extensions["rules"] = result.Contrast.Rules;
            extensions["suggestedBrandColor"] = result.Contrast.SuggestedBrandColor;
        }

        return Problem(
            statusCode: result.ErrorCode == "identity.contrast_failed" ? StatusCodes.Status422UnprocessableEntity : StatusCodes.Status400BadRequest,
            title: "The store identity could not be saved.",
            extensions: extensions);
    }

    [HttpPost("admin/settings/identity/preview")]
    [Authorize(Policy = "settings.write")]
    [ProducesResponseType<PreviewStoreIdentityResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PreviewStoreIdentityResult>> Preview([FromBody] PreviewStoreIdentityInput identity, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new PreviewStoreIdentityQuery(identity), cancellationToken));
}
