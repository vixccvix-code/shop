using Shop.Application.Catalog.Products;

namespace Shop.Application.Tests;

public sealed class ProductListQueryValidatorTests
{
    [Fact]
    public void The_defaults_are_valid()
    {
        Assert.True(new ProductListQueryValidator().Validate(new ProductListQuery()).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void The_page_size_stays_between_one_and_one_hundred(int pageSize)
    {
        Assert.False(new ProductListQueryValidator().Validate(new ProductListQuery(PageSize: pageSize)).IsValid);
    }

    [Fact]
    public void An_unknown_sort_is_refused()
    {
        var result = new ProductListQueryValidator().Validate(new ProductListQuery(Sort: "cheapest"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("Sort must be one of"));
    }

    [Fact]
    public void A_price_range_that_is_upside_down_is_refused()
    {
        var result = new ProductListQueryValidator().Validate(new ProductListQuery(MinPrice: 200m, MaxPrice: 100m));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("maxPrice"));
    }

    [Theory]
    [InlineData(ProductSort.Newest)]
    [InlineData(ProductSort.PriceAsc)]
    [InlineData(ProductSort.PriceDesc)]
    [InlineData(ProductSort.Discount)]
    [InlineData(ProductSort.BestSelling)]
    public void Every_sort_08_names_is_accepted(string sort)
    {
        Assert.True(new ProductListQueryValidator().Validate(new ProductListQuery(Sort: sort)).IsValid);
    }
}
