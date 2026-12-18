namespace Shop.Application.Catalog.Products;

/// <summary>
/// 08: GET /admin/products/export and GET /admin/products/import-template. One column list so the
/// export and the template cannot drift, and the import reads the same headers back.
/// </summary>
public static class ProductSpreadsheet
{
    public static readonly string[] Columns =
    [
        "sku",
        "name_ar",
        "name_en",
        "slug",
        "barcode",
        "price",
        "discount_type",
        "discount_value",
        "stock_qty",
        "low_stock_threshold",
        "status",
        "categories",
        "tags"
    ];

    /// <summary>One example row, so the template explains itself without a document beside it.</summary>
    public static readonly string[] ExampleRow =
    [
        "TS-100",
        "تي شيرت قطن",
        "Cotton tee",
        "cotton-tee",
        "6221031000000",
        "349.00",
        "percent",
        "20",
        "12",
        "3",
        "draft",
        "tshirts",
        "flash-sale"
    ];

    public sealed record Row(IReadOnlyList<string> Values);
}

public sealed record ExportProductsQuery : MediatR.IRequest<IReadOnlyList<ProductSpreadsheet.Row>>;
