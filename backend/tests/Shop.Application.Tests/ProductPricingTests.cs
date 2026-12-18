using Shop.Domain.Catalog;

namespace Shop.Application.Tests;

public sealed class ProductPricingTests
{
    [Fact]
    public void No_discount_leaves_the_price_untouched()
    {
        Assert.Equal(69.00m, ProductPricing.ComputeSalePrice(69.00m, null, null));
    }

    [Fact]
    public void Percent_discount_subtracts_its_share_of_the_price()
    {
        Assert.Equal(44.85m, ProductPricing.ComputeSalePrice(69.00m, DiscountType.Percent, 35m));
    }

    [Fact]
    public void Fixed_discount_subtracts_its_value()
    {
        Assert.Equal(59.00m, ProductPricing.ComputeSalePrice(69.00m, DiscountType.Fixed, 10m));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(120)]
    public void A_discount_that_would_go_negative_stops_at_zero(int percent)
    {
        Assert.Equal(0m, ProductPricing.ComputeSalePrice(50m, DiscountType.Percent, percent));
    }

    [Fact]
    public void The_sale_price_rounds_to_two_decimals()
    {
        Assert.Equal(67.00m, ProductPricing.ComputeSalePrice(100m, DiscountType.Percent, 33m));
    }

    [Fact]
    public void The_badge_percentage_comes_from_the_two_prices()
    {
        Assert.Equal(35, ProductPricing.ComputeDiscountPercent(69.00m, 44.85m));
        Assert.Equal(0, ProductPricing.ComputeDiscountPercent(69.00m, 69.00m));
    }
}
