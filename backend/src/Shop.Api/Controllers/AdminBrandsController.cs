using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Brands;

namespace Shop.Api.Controllers;

/// <summary>
/// 08 lists brands under "Catalog structure" without annotating a permission of their own, so they
/// use products.write: a brand is catalog content, not category structure.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/brands")]
[Authorize(Policy = "products.write")]
public sealed class AdminBrandsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BrandItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BrandItem>>> List(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new BrandListQuery(), cancellationToken));

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] BrandInput brand, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateBrandCommand(brand), cancellationToken);

        return result.Id is { } id
            ? StatusCode(StatusCodes.Status201Created, new { id })
            : Conflict(result.ErrorCode!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] BrandInput brand, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateBrandCommand(id, brand), cancellationToken);

        return result.Id is not null
            ? NoContent()
            : result.ErrorCode == "brand.not_found" ? NotFoundProblem(result.ErrorCode) : Conflict(result.ErrorCode!);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteBrandCommand(id), cancellationToken)).Id is not null
            ? NoContent()
            : NotFoundProblem("brand.not_found");

    private ObjectResult Conflict(string code) =>
        Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "The brand conflicts with an existing one.",
            extensions: new Dictionary<string, object?> { ["code"] = code });

    private ObjectResult NotFoundProblem(string code) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Not found.",
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
