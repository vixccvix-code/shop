using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Brands;

public sealed class BrandListQueryHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<BrandListQuery, IReadOnlyList<BrandItem>>
{
    public async Task<IReadOnlyList<BrandItem>> Handle(BrandListQuery request, CancellationToken cancellationToken) =>
        (await catalog.BrandsAsync(cancellationToken))
            .Where(brand => !brand.IsDeleted)
            .OrderBy(brand => brand.SortOrder)
            .ThenBy(brand => brand.NameAr, StringComparer.Ordinal)
            .Select(brand => new BrandItem(brand.Id, brand.NameAr, brand.NameEn, brand.Slug, brand.LogoUrl, brand.IsActive, brand.SortOrder))
            .ToList();
}

public sealed class CreateBrandCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<CreateBrandCommand, BrandResult>
{
    public async Task<BrandResult> Handle(CreateBrandCommand request, CancellationToken cancellationToken)
    {
        if (await catalog.BrandSlugExistsAsync(request.Brand.Slug.Trim(), null, cancellationToken))
        {
            return BrandResult.Rejected("brand.slug_taken");
        }

        var now = DateTimeOffset.UtcNow;
        var brand = new Brand
        {
            Id = Guid.NewGuid(),
            NameAr = request.Brand.NameAr.Trim(),
            NameEn = string.IsNullOrWhiteSpace(request.Brand.NameEn) ? null : request.Brand.NameEn.Trim(),
            Slug = request.Brand.Slug.Trim(),
            LogoUrl = request.Brand.LogoUrl,
            IsActive = request.Brand.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        await catalog.AddBrandAsync(brand, cancellationToken);
        await catalog.SaveChangesAsync(cancellationToken);

        return BrandResult.Done(brand.Id);
    }
}

public sealed class UpdateBrandCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<UpdateBrandCommand, BrandResult>
{
    public async Task<BrandResult> Handle(UpdateBrandCommand request, CancellationToken cancellationToken)
    {
        var brand = await catalog.FindBrandAsync(request.Id, cancellationToken);

        if (brand is null)
        {
            return BrandResult.Rejected("brand.not_found");
        }

        if (await catalog.BrandSlugExistsAsync(request.Brand.Slug.Trim(), brand.Id, cancellationToken))
        {
            return BrandResult.Rejected("brand.slug_taken");
        }

        brand.NameAr = request.Brand.NameAr.Trim();
        brand.NameEn = string.IsNullOrWhiteSpace(request.Brand.NameEn) ? null : request.Brand.NameEn.Trim();
        brand.Slug = request.Brand.Slug.Trim();
        brand.LogoUrl = request.Brand.LogoUrl;
        brand.IsActive = request.Brand.IsActive;
        brand.UpdatedAt = DateTimeOffset.UtcNow;

        await catalog.SaveChangesAsync(cancellationToken);

        return BrandResult.Done(brand.Id);
    }
}

public sealed class DeleteBrandCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<DeleteBrandCommand, BrandResult>
{
    public async Task<BrandResult> Handle(DeleteBrandCommand request, CancellationToken cancellationToken)
    {
        var brand = await catalog.FindBrandAsync(request.Id, cancellationToken);

        if (brand is null)
        {
            return BrandResult.Rejected("brand.not_found");
        }

        brand.IsDeleted = true;
        brand.UpdatedAt = DateTimeOffset.UtcNow;

        await catalog.SaveChangesAsync(cancellationToken);

        return BrandResult.Done(brand.Id);
    }
}
