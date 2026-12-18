namespace Shop.Application.Common;

/// <summary>08-api-contract.md: lists answer with page, pageSize and the total, so the admin can page.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
