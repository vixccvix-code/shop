using Microsoft.EntityFrameworkCore;
using Shop.Application.Catalog.Products;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;
using Shop.Domain.Common;

namespace Shop.Infrastructure.Persistence;

public sealed class ProductRepository(ShopDbContext database) : IProductRepository
{
    public async Task<bool> TryDeductStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        var affected = await database.Products
            .Where(product => product.Id == productId && product.StockQty >= quantity && !product.IsDeleted)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(product => product.StockQty, product => product.StockQty - quantity)
                    .SetProperty(product => product.UpdatedAt, DateTimeOffset.UtcNow),
                cancellationToken);

        return affected == 1;
    }

    public Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken) =>
        database.Products
            .Where(product => product.Id == productId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(product => product.StockQty, product => product.StockQty + quantity)
                    .SetProperty(product => product.UpdatedAt, DateTimeOffset.UtcNow),
                cancellationToken);

    public Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        database.Products.Add(product);
        return Task.CompletedTask;
    }

    public Task<Product?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        database.Products
            .Include(product => product.Brand)
            .Include(product => product.Categories)
            .Include(product => product.Tags)
            .Include(product => product.Images)
            .FirstOrDefaultAsync(product => product.Slug == slug && !product.IsDeleted, cancellationToken);

    public Task<Product?> FindBySkuAsync(string sku, CancellationToken cancellationToken) =>
        database.Products
            .Include(product => product.Categories)
            .Include(product => product.Tags)
            .FirstOrDefaultAsync(product => product.Sku == sku && !product.IsDeleted, cancellationToken);

    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        database.Products
            .Include(product => product.Categories)
            .Include(product => product.Tags)
            .Include(product => product.Images)
            .FirstOrDefaultAsync(product => product.Id == id && !product.IsDeleted, cancellationToken);

    /// <summary>
    /// 08's facets: the brands with their counts, the price range and the counters, all over the same
    /// filtered set as the page. The brand grouping happens in memory because the count of brands is
    /// small and grouping through a navigation in SQL does not translate cleanly here.
    /// </summary>
    public async Task<Shop.Application.Catalog.Public.PublicFacets> FacetsAsync(
        Shop.Application.Catalog.Products.ProductListQuery query,
        CancellationToken cancellationToken)
    {
        var filtered = await FilteredAsync(query, cancellationToken);

        if (filtered is null)
        {
            return new Shop.Application.Catalog.Public.PublicFacets([], 0m, 0m, 0, 0, 0);
        }

        var brandRows = await filtered
            .Where(product => product.BrandId != null)
            .Select(product => new { BrandId = product.BrandId!.Value, Name = product.Brand!.NameAr })
            .ToListAsync(cancellationToken);

        var brands = brandRows
            .GroupBy(row => row.BrandId)
            .Select(group => new Shop.Application.Catalog.Public.FacetBrand(group.Key, group.First().Name, group.Count()))
            .OrderByDescending(brand => brand.Count)
            .ThenBy(brand => brand.Name, StringComparer.Ordinal)
            .ToList();

        var total = await filtered.CountAsync(cancellationToken);
        var onSale = await filtered.CountAsync(product => product.SalePrice < product.Price, cancellationToken);
        var inStock = await filtered.CountAsync(product => product.StockQty > 0, cancellationToken);

        var minPrice = total == 0 ? 0m : await filtered.MinAsync(product => product.SalePrice, cancellationToken);
        var maxPrice = total == 0 ? 0m : await filtered.MaxAsync(product => product.SalePrice, cancellationToken);

        return new Shop.Application.Catalog.Public.PublicFacets(brands, minPrice, maxPrice, total, onSale, inStock);
    }

    public Task<bool> SkuExistsAsync(string sku, Guid? exceptProductId, CancellationToken cancellationToken) =>
        database.Products.AnyAsync(
            product => product.Sku == sku && (exceptProductId == null || product.Id != exceptProductId),
            cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? exceptProductId, CancellationToken cancellationToken) =>
        database.Products.AnyAsync(
            product => product.Slug == slug && (exceptProductId == null || product.Id != exceptProductId),
            cancellationToken);

    public Task<string?> BrandNameAsync(Guid brandId, CancellationToken cancellationToken) =>
        database.Brands.Where(brand => brand.Id == brandId).Select(brand => brand.NameAr).FirstOrDefaultAsync(cancellationToken);

    public async Task<(IReadOnlyList<Product> Items, int Total)> ListAsync(
        ProductListQuery query,
        CancellationToken cancellationToken)
    {
        var products = await FilteredAsync(query, cancellationToken);

        if (products is null)
        {
            return ([], 0);
        }

        var total = await products.CountAsync(cancellationToken);

        // T207: with a search term and no explicit sort, the closest match comes first. similarity() is
        // the trigram index's own measure, so ranking and filtering use the same machinery.
        if (!string.IsNullOrWhiteSpace(query.Q) && query.Sort == ProductSort.Newest)
        {
            var normalizedTerm = ArabicNormalizer.Normalize(query.Q.Trim());
            products = products
                .OrderByDescending(product => EF.Functions.TrigramsSimilarity(product.SearchText, normalizedTerm))
                .ThenByDescending(product => product.CreatedAt)
                .ThenBy(product => product.Id);

            var ranked = await products
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            return (ranked, total);
        }

        products = query.Sort switch
        {
            ProductSort.PriceAsc => products.OrderBy(product => product.SalePrice).ThenBy(product => product.Id),
            ProductSort.PriceDesc => products.OrderByDescending(product => product.SalePrice).ThenBy(product => product.Id),
            ProductSort.BestSelling => products.OrderByDescending(product => product.SalesCount).ThenBy(product => product.Id),
            ProductSort.Discount => products
                .OrderByDescending(product => product.Price == 0m ? 0m : (product.Price - product.SalePrice) / product.Price)
                .ThenBy(product => product.Id),
            _ => products.OrderByDescending(product => product.CreatedAt).ThenBy(product => product.Id)
        };

        var items = await products
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>
    /// Every filter 08 lists, in one place, so the list and its facets cannot drift apart. Null means the
    /// filter can match nothing (an unknown tag), which the caller turns into an empty page.
    /// </summary>
    private async Task<IQueryable<Product>?> FilteredAsync(ProductListQuery query, CancellationToken cancellationToken)
    {
        // The cards the list returns carry the brand name and the main image, so both are loaded here;
        // split queries keep the two collections from multiplying each other's rows.
        var products = database.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(product => product.Brand)
            .Include(product => product.Images)
            .Where(product => !product.IsDeleted);

        if (query.Status is { } status)
        {
            var wanted = status == ProductStatusFilter.Published ? ProductStatus.Published : ProductStatus.Draft;
            products = products.Where(product => product.Status == wanted);
        }

        if (query.CategoryId is { } categoryId)
        {
            products = products.Where(product => product.Categories.Any(link => link.CategoryId == categoryId));
        }

        if (!string.IsNullOrWhiteSpace(query.CategorySlug))
        {
            var slug = query.CategorySlug.Trim();
            products = products.Where(product => product.Categories.Any(
                link => database.Categories.Any(category => category.Id == link.CategoryId && category.Slug == slug)));
        }

        if (query.BrandId is { } brandId)
        {
            products = products.Where(product => product.BrandId == brandId);
        }

        // 08's price filters are what the customer pays, so they compare against the sale price.
        if (query.MinPrice is { } minPrice)
        {
            products = products.Where(product => product.SalePrice >= minPrice);
        }

        if (query.MaxPrice is { } maxPrice)
        {
            products = products.Where(product => product.SalePrice <= maxPrice);
        }

        if (query.OnSale == true)
        {
            products = products.Where(product => product.DiscountType != null && product.SalePrice < product.Price);
        }

        if (query.InStock is not null)
        {
            products = query.InStock.Value
                ? products.Where(product => product.StockQty > 0)
                : products.Where(product => product.StockQty <= 0);
        }

        if (!string.IsNullOrWhiteSpace(query.TagCode))
        {
            var tagCode = query.TagCode.Trim();
            var tagId = await database.Tags
                .Where(tag => tag.Code == tagCode)
                .Select(tag => (Guid?)tag.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (tagId is null)
            {
                return null;
            }

            products = products.Where(product => product.Tags.Any(link => link.TagId == tagId.Value));
        }

        // BR-6: the query normalizes the same way the stored search text was normalized.
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var normalized = ArabicNormalizer.Normalize(query.Q.Trim());

            if (normalized.Length > 0)
            {
                // BR-6: the term and the stored text are normalised the same way, and the LIKE is backed
                // by the trigram index the AddTrigramSearch migration creates (07 line 175).
                products = products.Where(product => product.SearchText.Contains(normalized));
            }
        }


        return products;
    }

    public Task<int> NextImageSortOrderAsync(Guid productId, CancellationToken cancellationToken) =>
        database.ProductImages
            .Where(image => image.ProductId == productId)
            .Select(image => (int?)image.SortOrder)
            .MaxAsync(cancellationToken)
            .ContinueWith(task => (task.Result ?? -1) + 1, cancellationToken);

    public Task<bool> HasImagesAsync(Guid productId, CancellationToken cancellationToken) =>
        database.ProductImages.AnyAsync(image => image.ProductId == productId, cancellationToken);

    public Task<ProductImage?> FindImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken) =>
        database.ProductImages.FirstOrDefaultAsync(
            image => image.Id == imageId && image.ProductId == productId,
            cancellationToken);

    public Task AddImageAsync(ProductImage image, CancellationToken cancellationToken)
    {
        database.ProductImages.Add(image);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ProductImage>> ImagesAsync(Guid productId, CancellationToken cancellationToken) =>
        await database.ProductImages
            .Where(image => image.ProductId == productId)
            .OrderBy(image => image.SortOrder)
            .ToListAsync(cancellationToken);

    public void RemoveImage(ProductImage image) => database.ProductImages.Remove(image);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => database.SaveChangesAsync(cancellationToken);
}
