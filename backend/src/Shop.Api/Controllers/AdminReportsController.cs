using Asp.Versioning;
using ClosedXML.Excel;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Reports;

namespace Shop.Api.Controllers;

/// <summary>08 line 160: the three reports and their exports.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/reports")]
[Authorize(Policy = "orders.read")]
public sealed class AdminReportsController(ISender sender) : ControllerBase
{
    private const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>A missing range means the last thirty days, which is what a report is usually asked for.</summary>
    private static (DateTimeOffset From, DateTimeOffset To) Window(DateTimeOffset? from, DateTimeOffset? to)
    {
        var end = (to ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var start = (from ?? end.AddDays(-30)).ToUniversalTime();

        return (start, end);
    }

    [HttpGet("sales")]
    public async Task<ActionResult<IReadOnlyList<SalesReportRow>>> Sales(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var (start, end) = Window(from, to);

        return Ok(await sender.Send(new SalesReportQuery(start, end), cancellationToken));
    }

    [HttpGet("products")]
    public async Task<ActionResult<IReadOnlyList<ProductReportRow>>> Products(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var (start, end) = Window(from, to);

        return Ok(await sender.Send(new ProductsReportQuery(start, end), cancellationToken));
    }

    [HttpGet("inventory")]
    public async Task<ActionResult<IReadOnlyList<InventoryReportRow>>> Inventory(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new InventoryReportQuery(), cancellationToken));

    /// <summary>08 line 160: the same three reports as a workbook, one sheet each for what was asked for.</summary>
    [HttpGet("{kind}/export")]
    public async Task<IActionResult> Export(
        string kind,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var (start, end) = Window(from, to);

        using var workbook = new XLWorkbook();

        switch (kind)
        {
            case "sales":
            {
                var sheet = workbook.AddWorksheet("sales");
                sheet.Cell(1, 1).Value = "اليوم";
                sheet.Cell(1, 2).Value = "الطلبات";
                sheet.Cell(1, 3).Value = "الإيراد";
                sheet.Cell(1, 4).Value = "الخصومات";
                sheet.Cell(1, 5).Value = "الشحن";

                var rows = await sender.Send(new SalesReportQuery(start, end), cancellationToken);

                for (var index = 0; index < rows.Count; index++)
                {
                    sheet.Cell(index + 2, 1).Value = rows[index].Day.ToString("yyyy-MM-dd");
                    sheet.Cell(index + 2, 2).Value = rows[index].Orders;
                    sheet.Cell(index + 2, 3).Value = rows[index].Revenue;
                    sheet.Cell(index + 2, 4).Value = rows[index].Discounts;
                    sheet.Cell(index + 2, 5).Value = rows[index].Shipping;
                }

                break;
            }

            case "products":
            {
                var sheet = workbook.AddWorksheet("products");
                sheet.Cell(1, 1).Value = "SKU";
                sheet.Cell(1, 2).Value = "المنتج";
                sheet.Cell(1, 3).Value = "المباع";
                sheet.Cell(1, 4).Value = "الإيراد";
                sheet.Cell(1, 5).Value = "المخزون";

                var rows = await sender.Send(new ProductsReportQuery(start, end), cancellationToken);

                for (var index = 0; index < rows.Count; index++)
                {
                    sheet.Cell(index + 2, 1).Value = rows[index].Sku;
                    sheet.Cell(index + 2, 2).Value = rows[index].NameAr;
                    sheet.Cell(index + 2, 3).Value = rows[index].Sold;
                    sheet.Cell(index + 2, 4).Value = rows[index].Revenue;
                    sheet.Cell(index + 2, 5).Value = rows[index].StockQty;
                }

                break;
            }

            case "inventory":
            {
                var sheet = workbook.AddWorksheet("inventory");
                sheet.Cell(1, 1).Value = "SKU";
                sheet.Cell(1, 2).Value = "المنتج";
                sheet.Cell(1, 3).Value = "المخزون";
                sheet.Cell(1, 4).Value = "حد التنبيه";
                sheet.Cell(1, 5).Value = "قيمة المخزون";

                var rows = await sender.Send(new InventoryReportQuery(), cancellationToken);

                for (var index = 0; index < rows.Count; index++)
                {
                    sheet.Cell(index + 2, 1).Value = rows[index].Sku;
                    sheet.Cell(index + 2, 2).Value = rows[index].NameAr;
                    sheet.Cell(index + 2, 3).Value = rows[index].StockQty;
                    sheet.Cell(index + 2, 4).Value = rows[index].LowStockThreshold;
                    sheet.Cell(index + 2, 5).Value = rows[index].StockValue;
                }

                break;
            }

            default:
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "There is no such report.",
                    extensions: new Dictionary<string, object?> { ["code"] = "report.unknown" });
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return File(stream.ToArray(), ContentType, $"{kind}-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }
}
