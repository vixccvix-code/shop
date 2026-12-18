using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Public;

namespace Shop.Api.Controllers;

/// <summary>
/// 08's public catalog reads (BR-5 keeps them under /api/v1, outside /admin). Anonymous by design: the
/// storefront renders them for visitors who have no account.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[AllowAnonymous]
public sealed class PublicCatalogController(ISender sender) : ControllerBase
{
    [HttpGet("categories/tree")]
    [ProducesResponseType<IReadOnlyList<PublicCategoryNode>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicCategoryNode>>> Tree(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new PublicCategoryTreeQuery(), cancellationToken));

    [HttpGet("products/{slug}")]
    [ProducesResponseType<PublicProduct>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicProduct>> Product(string slug, CancellationToken cancellationToken)
    {
        var product = await sender.Send(new GetPublicProductQuery(slug), cancellationToken);

        return product is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No such product.",
                extensions: new Dictionary<string, object?> { ["code"] = "product.not_found" })
            : Ok(product);
    }
}
