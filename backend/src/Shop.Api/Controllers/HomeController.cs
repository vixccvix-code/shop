using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Content;

namespace Shop.Api.Controllers;

/// <summary>08 line 16: the homepage in one call, every section with its data resolved.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/home")]
[AllowAnonymous]
public sealed class HomeController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HomePage>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HomePage>> Get(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetHomeQuery(), cancellationToken));
}
