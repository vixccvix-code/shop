namespace Shop.Domain.Catalog;

/// <summary>
/// One row of the product's specifications tab (11 §2 and 02 §US-S5):
/// stored as a jsonb array on products.specifications.
/// </summary>
public sealed class ProductSpecification
{
    public string LabelAr { get; set; } = string.Empty;

    public string ValueAr { get; set; } = string.Empty;

    public string? LabelEn { get; set; }

    public string? ValueEn { get; set; }
}
