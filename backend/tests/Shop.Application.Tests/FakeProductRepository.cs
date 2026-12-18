using Shop.Application.Catalog.Products;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Tests;

/// <summary>One fake for the product handlers, so each new repository method lands in one place.</summary>
internal sealed class FakeProductRepository : IProductRepository
{
    private readonly List<ProductImage> _images = [];

    public Task<bool> TryDeductStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        if (Product is null || Product.Id != productId || Product.StockQty < quantity)
        {
            return Task.FromResult(false);
        }

        Product.StockQty -= quantity;

        return Task.FromResult(true);
    }

    public Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        if (Product is not null && Product.Id == productId)
        {
            Product.StockQty += quantity;
        }

        return Task.CompletedTask;
    }

    public FakeProductRepository(Product? product = null, string? otherSku = null, IEnumerable<ProductImage>? images = null)
    {
        Product = product;
        OtherSku = otherSku;

        if (images is not null)
        {
            _images.AddRange(images);
        }
    }

    public Product? Product { get; }

    public string? OtherSku { get; }

    public Task AddAsync(Product product, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<Product?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Product?.Slug == slug ? Product : null);

    public Task<Product?> FindBySkuAsync(string sku, CancellationToken cancellationToken) =>
        Task.FromResult(Product?.Sku == sku ? Product : null);

    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Product?.Id == id ? Product : null);

    public Task<(IReadOnlyList<Product> Items, int Total)> ListAsync(
        ProductListQuery query,
        CancellationToken cancellationToken) => Task.FromResult<(IReadOnlyList<Product>, int)>(([], 0));

    public Task<Shop.Application.Catalog.Public.PublicFacets> FacetsAsync(
        Shop.Application.Catalog.Products.ProductListQuery query,
        CancellationToken cancellationToken) =>
        Task.FromResult(new Shop.Application.Catalog.Public.PublicFacets([], 0m, 0m, 0, 0, 0));

    public Task<bool> SkuExistsAsync(string sku, Guid? exceptProductId, CancellationToken cancellationToken) =>
        Task.FromResult(OtherSku is not null && string.Equals(OtherSku, sku, StringComparison.Ordinal));

    public Task<bool> SlugExistsAsync(string slug, Guid? exceptProductId, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public Task<string?> BrandNameAsync(Guid brandId, CancellationToken cancellationToken) =>
        Task.FromResult<string?>("زارا");

    public Task<int> NextImageSortOrderAsync(Guid productId, CancellationToken cancellationToken) =>
        Task.FromResult(_images.Count == 0 ? 0 : _images.Max(image => image.SortOrder) + 1);

    public Task<bool> HasImagesAsync(Guid productId, CancellationToken cancellationToken) =>
        Task.FromResult(_images.Any(image => image.ProductId == productId));

    public Task<ProductImage?> FindImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken) =>
        Task.FromResult(_images.FirstOrDefault(image => image.Id == imageId && image.ProductId == productId));

    public Task AddImageAsync(ProductImage image, CancellationToken cancellationToken)
    {
        _images.Add(image);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ProductImage>> ImagesAsync(Guid productId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProductImage>>(_images.Where(image => image.ProductId == productId).OrderBy(image => image.SortOrder).ToList());

    public void RemoveImage(ProductImage image) => _images.Remove(image);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
