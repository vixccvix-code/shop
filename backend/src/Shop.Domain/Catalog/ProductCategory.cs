namespace Shop.Domain.Catalog;

public sealed class ProductCategory
{
    public Guid ProductId { get; set; }

    public Guid CategoryId { get; set; }

    public bool IsPrimary { get; set; }
}
