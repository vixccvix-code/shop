namespace Shop.Application.Catalog.Products;

/// <summary>Null <see cref="ProductId"/> means the command was refused; <see cref="ErrorCode"/> says why.</summary>
public sealed record CreateProductResult(Guid? ProductId, string? ErrorCode, string? ErrorField)
{
    public static CreateProductResult Created(Guid id) => new(id, null, null);

    public static CreateProductResult Rejected(string errorCode, string errorField) =>
        new(null, errorCode, errorField);
}
