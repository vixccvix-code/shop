using Asp.Versioning;
using ClosedXML.Excel;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Catalog.Products;
using Shop.Application.Catalog.Products.Import;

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

    [HttpPost("import")]
    [Authorize(Policy = "products.write")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Import(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var result = await sender.Send(new ImportProductsCommand(content, file.FileName), cancellationToken);

        return result.JobId is { } jobId
            ? StatusCode(StatusCodes.Status202Accepted, new { jobId, total = result.Total })
            : Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The file could not be imported.",
                extensions: new Dictionary<string, object?> { ["code"] = result.ErrorCode });
    }

    [HttpGet("import/{jobId:guid}")]
    public async Task<IActionResult> ImportStatus(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await sender.Send(new ImportJobQuery(jobId), cancellationToken);

        return job is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No such import job.",
                extensions: new Dictionary<string, object?> { ["code"] = "import.not_found" })
            : Ok(job);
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
