using MediatR;

namespace Shop.Application.Catalog.Brands;

public sealed record BrandItem(
    Guid Id,
    string NameAr,
    string? NameEn,
    string Slug,
    string? LogoUrl,
    bool IsActive,
    int SortOrder);

public sealed record BrandInput(string NameAr, string? NameEn, string Slug, string? LogoUrl, bool IsActive);

public sealed record BrandListQuery : IRequest<IReadOnlyList<BrandItem>>;

public sealed record CreateBrandCommand(BrandInput Brand) : IRequest<BrandResult>;

public sealed record UpdateBrandCommand(Guid Id, BrandInput Brand) : IRequest<BrandResult>;

public sealed record DeleteBrandCommand(Guid Id) : IRequest<BrandResult>;

public sealed record BrandResult(Guid? Id, string? ErrorCode)
{
    public static BrandResult Done(Guid id) => new(id, null);

    public static BrandResult Rejected(string errorCode) => new(null, errorCode);
}
