using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Products;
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

    [HttpGet("products")]
    [ProducesResponseType<PublicProductPage>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicProductPage>> List(
        [FromQuery] string? q,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? categorySlug,
        [FromQuery] Guid? brandId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? onSale,
        [FromQuery] bool? inStock,
        [FromQuery] string? tag,
        [FromQuery] string sort = ProductSort.Newest,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 24,
        CancellationToken cancellationToken = default)
    {
        if (!ProductSort.All.Contains(sort))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Unknown sort.",
                extensions: new Dictionary<string, object?> { ["code"] = "products.sort_unknown" });
        }

        var query = new PublicProductListQuery(q, categoryId, categorySlug, brandId, minPrice, maxPrice, onSale, inStock, tag, sort, Math.Max(1, page), Math.Clamp(pageSize, 1, 60));

        return Ok(await sender.Send(query, cancellationToken));
    }

    /// <summary>08 line 54: the client owns the cart; this re-prices it and reports what moved.</summary>
    [HttpPost("cart/validate")]
    [ProducesResponseType<Shop.Application.Cart.CartView>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Shop.Application.Cart.CartView>> ValidateCart(
        [FromBody] IReadOnlyList<Shop.Application.Cart.CartLineInput> lines,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(new Shop.Application.Cart.ValidateCartQuery(lines), cancellationToken));

    [HttpGet("categories/{slug}")]
    [ProducesResponseType<PublicCategoryDetail>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicCategoryDetail>> Category(string slug, CancellationToken cancellationToken)
    {
        var category = await sender.Send(new GetPublicCategoryQuery(slug), cancellationToken);

        return category is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No such category.",
                extensions: new Dictionary<string, object?> { ["code"] = "category.not_found" })
            : Ok(category);
    }

    [HttpGet("search/suggest")]
    [ProducesResponseType<SearchSuggestions>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SearchSuggestions>> Suggest([FromQuery] string? q, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new SearchSuggestQuery(q), cancellationToken));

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
