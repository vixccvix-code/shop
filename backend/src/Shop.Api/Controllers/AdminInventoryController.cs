using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Common;
using Shop.Application.Inventory;
using Shop.Domain.Inventory;

namespace Shop.Api.Controllers;

/// <summary>08: the inventory screen, its inline adjustment and the movement ledger (inventory.write).</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/inventory")]
[Authorize(Policy = "inventory.write")]
public sealed class AdminInventoryController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<InventoryItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<InventoryItem>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool lowStockOnly = false,
        [FromQuery] string? q = null,
        CancellationToken cancellationToken = default) =>
        Ok(await sender.Send(new InventoryListQuery(page, pageSize, lowStockOnly, q), cancellationToken));

    [HttpPatch("{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Adjust(Guid productId, [FromBody] AdjustStockRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new AdjustStockCommand(productId, request.Delta, request.SetTo, request.Reason, request.Note),
            cancellationToken);

        if (result.Adjusted)
        {
            return Ok(new { productId, stockQty = result.QtyAfter });
        }

        var status = result.ErrorCode switch
        {
            "product.not_found" => StatusCodes.Status404NotFound,
            "stock.insufficient" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(
            statusCode: status,
            title: "The stock adjustment was refused.",
            extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    [HttpGet("{productId:guid}/movements")]
    [ProducesResponseType<IReadOnlyList<StockMovementItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StockMovementItem>>> Movements(Guid productId, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new StockMovementsQuery(productId), cancellationToken));

    public sealed record AdjustStockRequest(int? Delta, int? SetTo, StockReason Reason, string? Note);
}
