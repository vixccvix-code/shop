using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Products;
using Shop.Application.Common;
using Shop.Domain.Catalog;

namespace Shop.Api.Controllers;

/// <summary>
/// 08-api-contract.md's admin product routes, under /api/v1/admin (BR-5). Every action names the
/// permission 08 annotates for it, so a Staff token without products.write cannot publish.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/products")]
[Authorize]
public sealed class AdminProductsController(ISender sender) : ControllerBase
{
    private const string Read = "products.read";
    private const string Write = "products.write";

    [HttpGet]
    [Authorize(Policy = Read)]
    [ProducesResponseType<PagedResult<ProductListItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductListItem>>> List(
        [FromQuery] string? q,
        [FromQuery] ProductStatusFilter? status,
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
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await sender.Send(
            new ProductListQuery(q, status, categoryId, categorySlug, brandId, minPrice, maxPrice, onSale, inStock, tag, sort, page, pageSize),
            cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Read)]
    [ProducesResponseType<ProductDetail>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductDetail>> Get(Guid id, CancellationToken cancellationToken)
    {
        var product = await sender.Send(new GetProductQuery(id), cancellationToken);

        return product is null ? NotFoundProblem("product.not_found") : Ok(product);
    }

    [HttpPost]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] ProductInput product, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateProductCommand(product), cancellationToken);

        if (result.ProductId is not { } id)
        {
            return ConflictProblem(result.ErrorCode!);
        }

        return CreatedAtAction(nameof(Get), new { id, version = "1" }, new { id });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProductInput product, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateProductCommand(id, product), cancellationToken);

        if (result.ProductId is not null)
        {
            return NoContent();
        }

        return result.ErrorCode == "product.not_found"
            ? NotFoundProblem(result.ErrorCode)
            : ConflictProblem(result.ErrorCode!);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteProductCommand(id), cancellationToken)
            ? NoContent()
            : NotFoundProblem("product.not_found");

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> PatchStatus(Guid id, [FromBody] PatchStatusRequest request, CancellationToken cancellationToken) =>
        await sender.Send(new PatchProductStatusCommand(id, request.Status), cancellationToken)
            ? NoContent()
            : NotFoundProblem("product.not_found");

    [HttpPatch("{id:guid}/price")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> PatchPrice(Guid id, [FromBody] PatchPriceRequest request, CancellationToken cancellationToken) =>
        await sender.Send(new PatchProductPriceCommand(id, request.Price, request.Discount), cancellationToken)
            ? NoContent()
            : NotFoundProblem("product.not_found");

    [HttpPost("{id:guid}/images")]
    [Authorize(Policy = Write)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddImage(Guid id, IFormFile file, string? altAr, string? altEn, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var result = await sender.Send(new AddProductImageCommand(id, content, altAr, altEn), cancellationToken);

        if (result.ImageId is null)
        {
            return result.ErrorCode == "product.not_found"
                ? NotFoundProblem(result.ErrorCode)
                : BadRequestProblem(result.ErrorCode!);
        }

        return StatusCode(StatusCodes.Status201Created, new { id = result.ImageId, url = result.Url, thumbUrl = result.ThumbUrl });
    }

    [HttpPut("{id:guid}/images/order")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReorderImages(Guid id, [FromBody] ReorderImagesRequest request, CancellationToken cancellationToken) =>
        await sender.Send(new ReorderProductImagesCommand(id, request.ImageIds), cancellationToken)
            ? NoContent()
            : BadRequestProblem("image.order_invalid");

    [HttpPut("{id:guid}/images/{imageId:guid}/main")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetMainImage(Guid id, Guid imageId, CancellationToken cancellationToken) =>
        await sender.Send(new SetMainProductImageCommand(id, imageId), cancellationToken)
            ? NoContent()
            : NotFoundProblem("image.not_found");

    public sealed record ReorderImagesRequest(IReadOnlyList<Guid> ImageIds);

    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteProductImageCommand(id, imageId), cancellationToken)).Deleted
            ? NoContent()
            : NotFoundProblem("image.not_found");

    [HttpPost("bulk")]
    [Authorize(Policy = Write)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Bulk([FromBody] BulkRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new BulkProductActionCommand(request.Ids, request.Action, request.Payload?.PricePercent, request.Payload?.CategoryId),
            cancellationToken);

        if (result.ErrorCode is null)
        {
            return Ok(new { affected = result.Affected });
        }

        return result.ErrorCode == "product.not_found"
            ? NotFoundProblem(result.ErrorCode)
            : BadRequestProblem(result.ErrorCode);
    }

    public sealed record BulkPayload(decimal? PricePercent, Guid? CategoryId);

    public sealed record BulkRequest(IReadOnlyList<Guid> Ids, string Action, BulkPayload? Payload);

    public sealed record PatchStatusRequest(ProductStatus Status);

    public sealed record PatchPriceRequest(decimal Price, ProductDiscountInput? Discount);

    private ObjectResult NotFoundProblem(string code) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found.", extensions: new Dictionary<string, object?> { ["code"] = code });

    private ObjectResult ConflictProblem(string code) =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "The product conflicts with an existing one.", extensions: new Dictionary<string, object?> { ["code"] = code });

    private ObjectResult BadRequestProblem(string code) =>
        Problem(statusCode: StatusCodes.Status400BadRequest, title: "The request is not valid.", extensions: new Dictionary<string, object?> { ["code"] = code });
}
