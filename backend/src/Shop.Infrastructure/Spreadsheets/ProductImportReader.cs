using System.Globalization;
using ClosedXML.Excel;
using Shop.Application.Catalog.Products.Import;
using Shop.Application.Common.Interfaces;

namespace Shop.Infrastructure.Spreadsheets;

/// <summary>
/// Reads the xlsx the template produces, or a csv with the same header row. The header names are the
/// contract, so a file with different columns is refused instead of guessed at.
/// </summary>
public sealed class ProductImportReader : IProductImportReader
{
    public IReadOnlyList<ProductImportRow> Read(Stream content, string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        var rows = extension switch
        {
            ".xlsx" => ReadWorkbook(content),
            ".csv" => ReadCsv(content),
            _ => throw new InvalidOperationException($"'{extension}' is not an xlsx or csv file.")
        };

        return rows;
    }

    private static IReadOnlyList<ProductImportRow> ReadWorkbook(Stream content)
    {
        using var workbook = new XLWorkbook(content);
        var sheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("The workbook has no sheet.");

        var header = sheet.Row(1).CellsUsed().Select(cell => cell.GetString().Trim().ToLowerInvariant()).ToList();
        var rows = new List<ProductImportRow>();

        foreach (var row in sheet.RowsUsed().Skip(1))
        {
            var values = header
                .Select((name, index) => (name, value: row.Cell(index + 1).GetString().Trim()))
                .ToDictionary(pair => pair.name, pair => pair.value);

            if (values.Values.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            rows.Add(ToRow(row.RowNumber(), values));
        }

        return rows;
    }

    private static IReadOnlyList<ProductImportRow> ReadCsv(Stream content)
    {
        using var reader = new StreamReader(content);
        var lines = new List<string>();

        while (reader.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        if (lines.Count < 2)
        {
            return [];
        }

        var header = SplitCsv(lines[0]).Select(name => name.Trim().ToLowerInvariant()).ToList();
        var rows = new List<ProductImportRow>();

        for (var index = 1; index < lines.Count; index++)
        {
            var cells = SplitCsv(lines[index]);

            if (cells.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            var values = header
                .Select((name, position) => (name, value: position < cells.Count ? cells[position].Trim() : string.Empty))
                .ToDictionary(pair => pair.name, pair => pair.value);

            rows.Add(ToRow(index + 1, values));
        }

        return rows;
    }

    /// <summary>Commas inside quotes stay in the field; a doubled quote is one quote.</summary>
    private static List<string> SplitCsv(string line)
    {
        var cells = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];

            if (character == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    current.Append('"');
                    index++;
                    continue;
                }

                inQuotes = !inQuotes;
                continue;
            }

            if (character == ',' && !inQuotes)
            {
                cells.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(character);
        }

        cells.Add(current.ToString());
        return cells;
    }

    private static ProductImportRow ToRow(int line, IReadOnlyDictionary<string, string> values)
    {
        string? Read(string name) => values.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

        decimal? ReadDecimal(string name) =>
            decimal.TryParse(Read(name), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

        int? ReadInt(string name) =>
            int.TryParse(Read(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

        return new ProductImportRow(
            line,
            Read("sku") ?? string.Empty,
            Read("name_ar"),
            Read("name_en"),
            Read("slug"),
            ReadDecimal("price"),
            Read("discount_type"),
            ReadDecimal("discount_value"),
            ReadInt("stock_qty"),
            ReadInt("low_stock_threshold"),
            Read("status"));
    }
}
