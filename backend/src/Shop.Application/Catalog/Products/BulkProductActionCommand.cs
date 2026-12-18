using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// 08: POST /admin/products/bulk with {ids, action: publish|unpublish|delete|price_percent, payload}.
/// move_category is also listed there; it needs the product's category links rewritten, which is
/// the same shape as the update path, so it is handled in this command rather than by the client.
/// </summary>
public sealed record BulkProductActionCommand(
    IReadOnlyList<Guid> Ids,
    string Action,
    decimal? PricePercent = null,
    Guid? CategoryId = null) : IRequest<BulkProductActionResult>;

public sealed record BulkProductActionResult(int Affected, string? ErrorCode)
{
    public static BulkProductActionResult Done(int affected) => new(affected, null);

    public static BulkProductActionResult Rejected(string errorCode) => new(0, errorCode);
}

public static class BulkProductActions
{
    public const string Publish = "publish";
    public const string Unpublish = "unpublish";
    public const string Delete = "delete";
    public const string PricePercent = "price_percent";
    public const string MoveCategory = "move_category";

    public static readonly string[] All = [Publish, Unpublish, Delete, PricePercent, MoveCategory];
}
