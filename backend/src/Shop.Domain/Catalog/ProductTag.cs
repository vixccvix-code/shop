namespace Shop.Domain.Catalog;

public sealed class ProductTag
{
    public Guid ProductId { get; set; }

    public Guid TagId { get; set; }
}
