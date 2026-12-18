namespace Shop.Application.Catalog.Categories;

public sealed record CategoryCommandResult(Guid? Id, string? ErrorCode)
{
    public static CategoryCommandResult Done(Guid id) => new(id, null);

    public static CategoryCommandResult Rejected(string errorCode) => new(null, errorCode);
}
