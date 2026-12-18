using Asp.Versioning;
using ClosedXML.Excel;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Products;

namespace Shop.Api.Controllers;

/// <summary>
/// 08's spreadsheet routes: export and the import template. The import itself (POST /import with a
/// job id, GET /import/{jobId}) needs a background runner and is the next piece of T111.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/products")]
[Authorize(Policy = "products.read")]
public sealed class AdminProductSpreadsheetController(ISender sender) : ControllerBase
{
    private const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("export")]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        var rows = await sender.Send(new ExportProductsQuery(), cancellationToken);

        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("products");
        WriteHeader(sheet);

        for (var index = 0; index < rows.Count; index++)
        {
            for (var column = 0; column < ProductSpreadsheet.Columns.Length; column++)
            {
                sheet.Cell(index + 2, column + 1).Value = rows[index].Values[column];
            }
        }

        return File(ToBytes(workbook), ContentType, $"products-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    [HttpGet("import-template")]
    public IActionResult Template()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("products");
        WriteHeader(sheet);

        for (var column = 0; column < ProductSpreadsheet.Columns.Length; column++)
        {
            sheet.Cell(2, column + 1).Value = ProductSpreadsheet.ExampleRow[column];
        }

        return File(ToBytes(workbook), ContentType, "products-template.xlsx");
    }

    private static void WriteHeader(IXLWorksheet sheet)
    {
        for (var column = 0; column < ProductSpreadsheet.Columns.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = ProductSpreadsheet.Columns[column];
            sheet.Cell(1, column + 1).Style.Font.Bold = true;
        }

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
    }

    private static byte[] ToBytes(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
