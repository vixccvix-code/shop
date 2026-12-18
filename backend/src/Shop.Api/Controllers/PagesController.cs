using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Content;

namespace Shop.Api.Controllers;

/// <summary>08 line 20: the static pages the storefront and the product page's third tab read.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/pages")]
[AllowAnonymous]
public sealed class PagesController(ISender sender) : ControllerBase
{
    [HttpGet("{slug}")]
    [ProducesResponseType<StaticPageView>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StaticPageView>> Get(string slug, CancellationToken cancellationToken)
    {
        var page = await sender.Send(new GetStaticPageQuery(slug), cancellationToken);

        return page is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No such page.",
                extensions: new Dictionary<string, object?> { ["code"] = "page.not_found" })
            : Ok(page);
    }
}
