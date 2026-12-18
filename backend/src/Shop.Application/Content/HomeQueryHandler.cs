using System.Text.Json;
using MediatR;
using Shop.Application.Catalog.Products;
using Shop.Application.Catalog.Public;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Content;

/// <summary>
/// 08 line 16: every visible section in order, with its banners or products already resolved, in one call.
/// The storefront must not have to make a second request to draw the homepage.
/// </summary>
public sealed class GetHomeQueryHandler(IContentRepository content, IProductRepository products, ICatalogStructureRepository catalog)
    : IRequestHandler<GetHomeQuery, HomePage>
{
    public async Task<HomePage> Handle(GetHomeQuery request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var sections = (await content.SectionsAsync(cancellationToken))
            .Where(section => request.IncludeHidden || section.IsVisibleAt(now))
            .OrderBy(section => section.SortOrder)
            .ToList();

        var banners = (await content.BannersAsync(request.IncludeHidden, cancellationToken)).ToDictionary(banner => banner.Id);
        var views = new List<HomeSectionView>();

        foreach (var section in sections)
        {
            using var config = JsonDocument.Parse(string.IsNullOrWhiteSpace(section.Config) ? "{}" : section.Config);
            var root = config.RootElement;

            var bannerIds = ReadIds(root, "bannerIds");
            var categoryIds = ReadIds(root, "categoryIds");
            var brandIds = ReadIds(root, "brandIds");
            var html = root.TryGetProperty("html", out var htmlValue) ? htmlValue.GetString() : null;
            var autoplay = root.TryGetProperty("autoplayMs", out var autoplayValue) && autoplayValue.TryGetInt32(out var ms) ? ms : 5000;

            var sectionBanners = bannerIds
                .Where(banners.ContainsKey)
                .Select(id => banners[id].ToView())
                .ToList();

            var sectionProducts = section.Type switch
            {
                Domain.Content.SectionType.ProductCarousel => await CarouselProductsAsync(root, products, cancellationToken),
                _ => new List<ProductCard>()
            };

            views.Add(new HomeSectionView(
                section.Id,
                section.Type.ToWire(),
                section.TitleAr,
                section.SeeAllLink,
                sectionBanners,
                sectionProducts,
                categoryIds,
                brandIds,
                html,
                autoplay));
        }

        return new HomePage(views);
    }

    /// <summary>07's config for a product carousel: source, tag code, category, brand, explicit ids, limit.</summary>
    private static async Task<List<ProductCard>> CarouselProductsAsync(
        JsonElement config,
        IProductRepository products,
        CancellationToken cancellationToken)
    {
        var source = config.TryGetProperty("source", out var sourceValue) ? sourceValue.GetString() : "newest";
        var limit = config.TryGetProperty("limit", out var limitValue) && limitValue.TryGetInt32(out var parsed) ? Math.Clamp(parsed, 1, 24) : 12;
        var tagCode = config.TryGetProperty("tagCode", out var tagValue) ? tagValue.GetString() : null;
        var categoryId = config.TryGetProperty("categoryId", out var categoryValue) && categoryValue.ValueKind == JsonValueKind.String
            ? Guid.TryParse(categoryValue.GetString(), out var parsedCategory) ? parsedCategory : (Guid?)null
            : null;
        var brandId = config.TryGetProperty("brandId", out var brandValue) && brandValue.ValueKind == JsonValueKind.String
            ? Guid.TryParse(brandValue.GetString(), out var parsedBrand) ? parsedBrand : (Guid?)null
            : null;

        var sort = source == "best_selling" ? ProductSort.BestSelling : ProductSort.Newest;

        var (items, _) = await products.ListAsync(
            new ProductListQuery(
                Status: ProductStatusFilter.Published,
                CategoryId: categoryId,
                BrandId: brandId,
                TagCode: tagCode,
                Sort: sort,
                PageSize: limit),
            cancellationToken);

        return items.Select(PublicProductListHandler.ToCard).ToList();
    }

    private static List<Guid> ReadIds(JsonElement config, string property) =>
        config.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.String && Guid.TryParse(item.GetString(), out _))
                .Select(item => Guid.Parse(item.GetString()!))
                .ToList()
            : [];
}
