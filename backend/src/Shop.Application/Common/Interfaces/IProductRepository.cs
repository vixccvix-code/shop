using Shop.Application.Catalog.Public;
using Shop.Domain.Catalog;

namespace Shop.Application.Common.Interfaces;

/// <summary>The persistence the product commands and queries need. Implemented in Infrastructure.</summary>
public interface IProductRepository
{
    /// <summary>
    /// Takes stock off a product only if enough is there, as one conditional statement. Two orders arriving
    /// together cannot both read ten units and both take ten: the database decides, and the loser is told so.
    /// </summary>
    Task<bool> TryDeductStockAsync(Guid productId, int quantity, CancellationToken cancellationToken);

    /// <summary>Puts stock back, used when an order is cancelled.</summary>
    Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken);

    Task AddAsync(Product product, CancellationToken cancellationToken);

    Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<Product?> FindBySkuAsync(string sku, CancellationToken cancellationToken);

    /// <summary>08: GET /products/{slug} — the storefront reads by slug, not by id.</summary>
    Task<Product?> FindBySlugAsync(string slug, CancellationToken cancellationToken);

    /// <summary>08's admin list: filters, sort and one page, plus the total for the pager.</summary>
    Task<(IReadOnlyList<Product> Items, int Total)> ListAsync(Catalog.Products.ProductListQuery query, CancellationToken cancellationToken);

    /// <summary>08: the counters, brand list and price range the PLP shows beside its filters.</summary>
    Task<PublicFacets> FacetsAsync(Catalog.Products.ProductListQuery query, CancellationToken cancellationToken);

    Task<bool> SkuExistsAsync(string sku, Guid? exceptProductId, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, Guid? exceptProductId, CancellationToken cancellationToken);

    /// <summary>BR-6 puts the brand's name into search_text, so the handlers need it.</summary>
    Task<string?> BrandNameAsync(Guid brandId, CancellationToken cancellationToken);

    Task<int> NextImageSortOrderAsync(Guid productId, CancellationToken cancellationToken);

    Task<bool> HasImagesAsync(Guid productId, CancellationToken cancellationToken);

    Task<ProductImage?> FindImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken);

    Task AddImageAsync(ProductImage image, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductImage>> ImagesAsync(Guid productId, CancellationToken cancellationToken);

    void RemoveImage(ProductImage image);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
