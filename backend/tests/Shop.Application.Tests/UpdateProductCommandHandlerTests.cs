using Shop.Application.Catalog.Products;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Tests;

public sealed class UpdateProductCommandHandlerTests
{
    private static Product ExistingProduct(Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Sku = "SKU-OLD",
        Slug = "old-slug",
        NameAr = "قديم",
        Price = 100m,
        SalePrice = 100m,
        StockQty = 5,
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow
    };

    private static ProductInput Input(string sku = "SKU-NEW", string slug = "new-slug", decimal price = 69m, decimal? percent = 35m) =>
        new(
            Sku: sku,
            Barcode: null,
            NameAr: "تي شيرت",
            NameEn: "T-shirt",
            Slug: slug,
            BrandId: null,
            ShortDescAr: null,
            ShortDescEn: null,
            DescriptionAr: null,
            DescriptionEn: null,
            Specifications: [],
            Price: price,
            Discount: percent is null ? null : new ProductDiscountInput(DiscountType.Percent, percent.Value, null, null),
            StockQty: 99,
            LowStockThreshold: 2,
            Status: ProductStatus.Published,
            CategoryIds: [Guid.NewGuid()],
            PrimaryCategoryId: null,
            TagIds: [],
            SeoTitle: null,
            SeoDescription: null);

    [Fact]
    public async Task A_missing_product_is_reported_as_not_found()
    {
        var handler = new UpdateProductCommandHandler(new FakeProductRepository());
        var result = await handler.Handle(new UpdateProductCommand(Guid.NewGuid(), Input()), CancellationToken.None);

        Assert.Equal("product.not_found", result.ErrorCode);
        Assert.Null(result.ProductId);
    }

    [Fact]
    public async Task A_sku_used_by_another_product_is_refused()
    {
        var product = ExistingProduct();
        var repository = new FakeProductRepository(product, otherSku: "SKU-NEW");
        var handler = new UpdateProductCommandHandler(repository);

        var result = await handler.Handle(new UpdateProductCommand(product.Id, Input()), CancellationToken.None);

        Assert.Equal("product.sku_taken", result.ErrorCode);
    }

    [Fact]
    public async Task A_valid_update_recomputes_the_sale_price_and_leaves_stock_alone()
    {
        var product = ExistingProduct();
        var handler = new UpdateProductCommandHandler(new FakeProductRepository(product));

        var result = await handler.Handle(new UpdateProductCommand(product.Id, Input()), CancellationToken.None);

        Assert.NotNull(result.ProductId);
        Assert.Equal(69m, product.Price);
        Assert.Equal(44.85m, product.SalePrice);
        Assert.Equal(ProductStatus.Published, product.Status);
        // Stock has its own command (inventory.write), so an update must not touch it.
        Assert.Equal(5, product.StockQty);
        // BR-6: search text is rewritten on save, from the name, the brand and the sku.
        Assert.Equal("تي شيرت t-shirt sku-new", product.SearchText);
    }

    private sealed class FakeProductRepository : IProductRepository
    {
        private readonly Product? _product;
        private readonly string? _otherSku;

        public FakeProductRepository(Product? product = null, string? otherSku = null)
        {
            _product = product;
            _otherSku = otherSku;
        }

        public Task AddAsync(Product product, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_product?.Id == id ? _product : null);

        public Task<bool> SkuExistsAsync(string sku, Guid? exceptProductId, CancellationToken cancellationToken) =>
            Task.FromResult(_otherSku is not null && string.Equals(_otherSku, sku, StringComparison.Ordinal));

        public Task<bool> SlugExistsAsync(string slug, Guid? exceptProductId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<string?> BrandNameAsync(Guid brandId, CancellationToken cancellationToken) =>
            Task.FromResult<string?>("زارا");

        public Task<(IReadOnlyList<Product> Items, int Total)> ListAsync(
            ProductListQuery query,
            CancellationToken cancellationToken) => Task.FromResult<(IReadOnlyList<Product>, int)>(([], 0));

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
