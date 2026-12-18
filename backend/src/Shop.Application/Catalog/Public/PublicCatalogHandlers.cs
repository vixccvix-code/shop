using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Public;

public sealed class PublicCategoryTreeQueryHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<PublicCategoryTreeQuery, IReadOnlyList<PublicCategoryNode>>
{
    public async Task<IReadOnlyList<PublicCategoryNode>> Handle(PublicCategoryTreeQuery request, CancellationToken cancellationToken)
    {
        var categories = (await catalog.CategoriesAsync(cancellationToken))
            .Where(category => !category.IsDeleted && category.IsActive)
            .ToList();

        return Build(categories, null);
    }

    private static List<PublicCategoryNode> Build(IReadOnlyList<Category> categories, Guid? parentId) =>
        categories
            .Where(category => category.ParentId == parentId)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.NameAr, StringComparer.Ordinal)
            .Select(category => new PublicCategoryNode(
                category.Id,
                category.ParentId,
                category.NameAr,
                category.NameEn,
                category.Slug,
                category.ImageUrl,
                category.Icon,
                category.SortOrder,
                Build(categories, category.Id)))
            .ToList();
}

public sealed class GetPublicProductQueryHandler(IProductRepository products)
    : IRequestHandler<GetPublicProductQuery, PublicProduct?>
{
    public async Task<PublicProduct?> Handle(GetPublicProductQuery request, CancellationToken cancellationToken)
    {
        var product = await products.FindBySlugAsync(request.Slug, cancellationToken);

        // A draft or deleted product is not on the storefront, even with the right slug.
        if (product is null || product.Status != ProductStatus.Published || product.IsDeleted)
        {
            return null;
        }

        return new PublicProduct(
            product.Id,
            product.Sku,
            product.NameAr,
            product.NameEn,
            product.Slug,
            product.Brand?.NameAr,
            product.ShortDescAr,
            product.DescriptionAr,
            product.Specifications,
            product.Price,
            product.SalePrice,
            ProductPricing.ComputeDiscountPercent(product.Price, product.SalePrice),
            product.StockQty > 0,
            product.StockQty > 0 && product.StockQty <= product.LowStockThreshold,
            product.Status,
            product.Images
                .OrderByDescending(image => image.IsMain)
                .ThenBy(image => image.SortOrder)
                .Select(image => new PublicProductImage(image.Url, image.ThumbUrl, image.IsMain))
                .ToList(),
            product.Categories.Select(link => link.CategoryId.ToString()).ToList(),
            product.SeoTitle,
            product.SeoDescription);
    }
}
