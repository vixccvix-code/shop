using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Content;

namespace Shop.Api.Controllers;

/// <summary>08 line 17: the header and footer trees the storefront renders, as a tree.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/menus")]
[AllowAnonymous]
public sealed class MenusController(ISender sender) : ControllerBase
{
    [HttpGet("{code}")]
    [ProducesResponseType<IReadOnlyList<MenuItemView>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MenuItemView>>> Get(string code, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetMenuQuery(code), cancellationToken));
}
