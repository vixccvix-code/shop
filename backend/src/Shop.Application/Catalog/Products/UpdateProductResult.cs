namespace Shop.Application.Catalog.Products;

public sealed record UpdateProductResult(Guid? ProductId, string? ErrorCode, string? ErrorField)
{
    public static UpdateProductResult Updated(Guid id) => new(id, null, null);

    public static UpdateProductResult Rejected(string errorCode, string? errorField = null) =>
        new(null, errorCode, errorField);
}
