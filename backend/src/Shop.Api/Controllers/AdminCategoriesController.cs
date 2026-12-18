using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Categories;

namespace Shop.Api.Controllers;

/// <summary>08: /admin/categories (tree, CRUD, reorder) under categories.write.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/categories")]
[Authorize(Policy = "categories.write")]
public sealed class AdminCategoriesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryNode>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryNode>>> Tree(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new CategoryTreeQuery(), cancellationToken));

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CategoryInput category, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateCategoryCommand(category), cancellationToken);

        return result.Id is { } id
            ? StatusCode(StatusCodes.Status201Created, new { id })
            : Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The category conflicts with an existing one.",
                extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] CategoryInput category, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateCategoryCommand(id, category), cancellationToken);

        return result.Id is not null
            ? NoContent()
            : Problem(
                statusCode: result.ErrorCode == "category.not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict,
                title: "The category could not be updated.",
                extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteCategoryCommand(id), cancellationToken)).Id is not null
            ? NoContent()
            : Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found.",
                extensions: new Dictionary<string, object?> { ["code"] = "category.not_found" });

    [HttpPut("reorder")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reorder([FromBody] ReorderRequest request, CancellationToken cancellationToken) =>
        await sender.Send(new ReorderCategoriesCommand(request.Positions), cancellationToken)
            ? NoContent()
            : Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The new order is not valid.",
                extensions: new Dictionary<string, object?> { ["code"] = "category.reorder_invalid" });

    public sealed record ReorderRequest(IReadOnlyList<CategoryPosition> Positions);
}
