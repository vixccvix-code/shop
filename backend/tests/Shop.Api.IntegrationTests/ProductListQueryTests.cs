using Microsoft.EntityFrameworkCore;
using Shop.Application.Catalog.Products;
using Shop.Domain.Catalog;
using Shop.Domain.Common;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T102's queries against a real PostgreSQL database: the filters, the sorts, the pager and the
/// by-id read. The rows are seeded with a per-run token so they cannot collide with anything else.
/// </summary>
public sealed class ProductListQueryTests : IAsyncLifetime
{
    private readonly string _token = $"t102{Environment.ProcessId}x{Random.Shared.Next(1000, 9999)}";
    private readonly List<Guid> _seeded = [];

    private static ShopDbContext NewContext()
    {
        var builder = new DbContextOptionsBuilder<ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        return new ShopDbContext(builder.Options);
    }

    private Product NewProduct(string nameAr, decimal price, decimal? percent, int stock, ProductStatus status, int minutesAgo)
    {
        var now = DateTimeOffset.UtcNow.AddMinutes(-minutesAgo);
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Sku = $"{_token}-{Guid.NewGuid():N}"[..40],
            Slug = $"{_token}-{Guid.NewGuid():N}"[..40],
            NameAr = nameAr,
            Price = price,
            DiscountType = percent is null ? null : DiscountType.Percent,
            DiscountValue = percent,
            StockQty = stock,
            LowStockThreshold = 5,
            Status = status,
            CreatedAt = now,
            UpdatedAt = now
        };

        product.SalePrice = ProductPricing.ComputeSalePrice(product.Price, product.DiscountType, product.DiscountValue);
        product.SearchText = ProductSearchText.Build(product.NameAr, product.NameEn, null, product.Sku);
        _seeded.Add(product.Id);

        return product;
    }

    private readonly int _digits = Random.Shared.Next(100000000, 999999999);

    private string _digitsLatin => _digits.ToString();

    private string _digitsAr => string.Concat(_digits.ToString().Select(digit => (char)('٠' + (digit - '0'))));

    public async Task InitializeAsync()
    {
        await using var database = NewContext();

        database.Products.AddRange(
            NewProduct($"{_token} تي شيرت قطن {_digitsAr}", 100m, 35m, 10, ProductStatus.Published, minutesAgo: 30),
            NewProduct($"{_token} بنطلون جينز", 50m, null, 0, ProductStatus.Draft, minutesAgo: 20),
            NewProduct($"{_token} جاكيت شتوي", 200m, null, 5, ProductStatus.Draft, minutesAgo: 10));

        await database.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.Products.Where(product => _seeded.Contains(product.Id)).ExecuteDeleteAsync();
    }

    private static ProductListQueryHandler Handler() => new(new ProductRepository(NewContext()));

    [Fact]
    public async Task A_search_term_matches_the_normalized_search_text()
    {
        // The stored name carries Arabic-Indic digits, so searching the Latin digits only matches if the query
        // was normalized the same way the stored text was. The digits are random per run, because a fixed
        // number also matches any row a killed run left behind, and then this test measures the database's
        // leftovers rather than the normalization.
        var page = await Handler().Handle(new ProductListQuery(Q: _digitsLatin), CancellationToken.None);

        Assert.Equal(1, page.Total);
        Assert.Contains("تي شيرت", page.Items[0].NameAr);
    }

    [Fact]
    public async Task The_list_sorts_by_price_ascending_on_the_sale_price()
    {
        var page = await Handler().Handle(
            new ProductListQuery(Q: _token, Sort: ProductSort.PriceAsc),
            CancellationToken.None);

        Assert.Equal(3, page.Total);
        Assert.Equal([50m, 65m, 200m], page.Items.Select(item => item.SalePrice).ToArray());
    }

    [Fact]
    public async Task The_on_sale_filter_keeps_only_discounted_products()
    {
        var page = await Handler().Handle(
            new ProductListQuery(Q: _token, OnSale: true),
            CancellationToken.None);

        Assert.Equal(1, page.Total);
        Assert.Equal(35, page.Items[0].DiscountPercent);
    }

    [Fact]
    public async Task The_in_stock_filter_keeps_only_products_with_stock()
    {
        var page = await Handler().Handle(
            new ProductListQuery(Q: _token, InStock: true),
            CancellationToken.None);

        Assert.Equal(2, page.Total);
    }

    [Fact]
    public async Task The_status_filter_keeps_only_published_products()
    {
        var page = await Handler().Handle(
            new ProductListQuery(Q: _token, Status: ProductStatusFilter.Published),
            CancellationToken.None);

        Assert.Equal(1, page.Total);
    }

    [Fact]
    public async Task The_pager_returns_one_page_and_the_full_total()
    {
        var page = await Handler().Handle(
            new ProductListQuery(Q: _token, Sort: ProductSort.Newest, Page: 2, PageSize: 2),
            CancellationToken.None);

        Assert.Equal(3, page.Total);
        Assert.Equal(2, page.TotalPages);
        Assert.Single(page.Items);
        // newest first: the jacket (10 minutes ago), then the jeans (20), then the t-shirt (30),
        // so page two of two-per-page is the t-shirt.
        Assert.Contains("تي شيرت", page.Items[0].NameAr);
    }

    [Fact]
    public async Task The_price_range_filters_on_the_sale_price()
    {
        var page = await Handler().Handle(
            new ProductListQuery(Q: _token, MinPrice: 60m, MaxPrice: 70m),
            CancellationToken.None);

        Assert.Equal(1, page.Total);
        Assert.Equal(65m, page.Items[0].SalePrice);
    }

    [Fact]
    public async Task The_by_id_read_returns_the_detail()
    {
        var id = _seeded[0];
        var detail = await new GetProductQueryHandler(new ProductRepository(NewContext()))
            .Handle(new GetProductQuery(id), CancellationToken.None);

        Assert.NotNull(detail);
        Assert.Equal(100m, detail.Price);
        Assert.Equal(65m, detail.SalePrice);
        Assert.Equal(35, detail.DiscountPercent);
        Assert.Equal(DiscountType.Percent, detail.DiscountType);
    }

    [Fact]
    public async Task A_missing_product_reads_as_null()
    {
        var detail = await new GetProductQueryHandler(new ProductRepository(NewContext()))
            .Handle(new GetProductQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(detail);
    }
}
