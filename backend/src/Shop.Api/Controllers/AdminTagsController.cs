using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Tags;

namespace Shop.Api.Controllers;

/// <summary>08: /admin/tags CRUD, on products.write for the same reason as brands.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/tags")]
[Authorize(Policy = "products.write")]
public sealed class AdminTagsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TagItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagItem>>> List(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new TagListQuery(), cancellationToken));

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] TagInput tag, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateTagCommand(tag), cancellationToken);

        return result.Id is { } id
            ? StatusCode(StatusCodes.Status201Created, new { id })
            : Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The tag conflicts with an existing one.",
                extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] TagInput tag, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateTagCommand(id, tag), cancellationToken);

        return result.Id is not null
            ? NoContent()
            : Problem(
                statusCode: result.ErrorCode == "tag.not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict,
                title: "The tag could not be updated.",
                extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteTagCommand(id), cancellationToken)).Id is not null
            ? NoContent()
            : Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found.",
                extensions: new Dictionary<string, object?> { ["code"] = "tag.not_found" });
}
