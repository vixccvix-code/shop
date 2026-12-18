using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Public;

public sealed class GetPublicCategoryQueryHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<GetPublicCategoryQuery, PublicCategoryDetail?>
{
    public async Task<PublicCategoryDetail?> Handle(GetPublicCategoryQuery request, CancellationToken cancellationToken)
    {
        var categories = (await catalog.CategoriesAsync(cancellationToken))
            .Where(category => !category.IsDeleted && category.IsActive)
            .ToList();

        var category = categories.FirstOrDefault(item => item.Slug == request.Slug);

        if (category is null)
        {
            return null;
        }

        // Walk up the parents for the breadcrumb, root first.
        var breadcrumb = new List<BreadcrumbLink>();
        var cursor = category;

        while (cursor is not null)
        {
            breadcrumb.Insert(0, new BreadcrumbLink(cursor.NameAr, cursor.Slug));
            cursor = categories.FirstOrDefault(item => item.Id == cursor.ParentId);
        }

        var children = categories
            .Where(item => item.ParentId == category.Id)
            .OrderBy(item => item.SortOrder)
            .Select(item => new PublicCategoryNode(
                item.Id,
                item.ParentId,
                item.NameAr,
                item.NameEn,
                item.Slug,
                item.ImageUrl,
                item.Icon,
                item.SortOrder,
                []))
            .ToList();

        return new PublicCategoryDetail(
            category.Id,
            category.NameAr,
            category.NameEn,
            category.Slug,
            category.SeoDescription,
            category.ImageUrl,
            breadcrumb,
            children);
    }
}

public sealed class SearchSuggestQueryHandler(ICatalogStructureRepository catalog, IProductRepository products)
    : IRequestHandler<SearchSuggestQuery, SearchSuggestions>
{
    private const int Limit = 8;

    public async Task<SearchSuggestions> Handle(SearchSuggestQuery request, CancellationToken cancellationToken)
    {
        var term = request.Q?.Trim();

        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
        {
            return new SearchSuggestions([]);
        }

        var items = new List<SuggestItem>();

        // Products come through the same list query, so the Arabic normalisation is the one BR-6 built.
        var page = await products.ListAsync(
            new Products.ProductListQuery(Q: term, Status: Products.ProductStatusFilter.Published, PageSize: Limit),
            cancellationToken);

        items.AddRange(page.Items.Select(product => new SuggestItem("product", product.NameAr, product.Slug)));

        var categories = (await catalog.CategoriesAsync(cancellationToken))
            .Where(category => !category.IsDeleted && category.IsActive
                && (category.NameAr.Contains(term, StringComparison.Ordinal) || (category.NameEn?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)))
            .Take(4);

        items.AddRange(categories.Select(category => new SuggestItem("category", category.NameAr, category.Slug)));

        var brands = (await catalog.BrandsAsync(cancellationToken))
            .Where(brand => !brand.IsDeleted && brand.NameAr.Contains(term, StringComparison.Ordinal))
            .Take(4);

        items.AddRange(brands.Select(brand => new SuggestItem("brand", brand.NameAr, brand.Slug)));

        return new SearchSuggestions(items.Take(Limit).ToList());
    }
}
