namespace Shop.Domain.Catalog;

public sealed class ProductImage
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public string Url { get; set; } = string.Empty;

    public string? ThumbUrl { get; set; }

    public string? AltAr { get; set; }

    public string? AltEn { get; set; }

    public int SortOrder { get; set; }

    public bool IsMain { get; set; }
}
