namespace Shop.Domain.Catalog;

/// <summary>
/// 08-api-contract.md: "الـ salePrice يحسبه السيرفر". The bounds come from 07-data-model.sql,
/// which constrains price >= 0, discount_value >= 0 and sale_price >= 0, so a discount can never
/// take the final price below zero and a percent can never exceed 100.
/// </summary>
public static class ProductPricing
{
    public const int MaxPercent = 100;

    /// <summary>Prices are numeric(12,2) in the database, so they round to two decimals.</summary>
    public static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal ComputeSalePrice(decimal price, DiscountType? type, decimal? value)
    {
        if (type is null || value is null || value.Value <= 0m)
        {
            return Round(price);
        }

        var amount = type == DiscountType.Percent ? price * value.Value / 100m : value.Value;
        var sale = price - amount;

        return sale <= 0m ? 0m : Round(sale);
    }

    /// <summary>The percentage the storefront badge shows, from the same inputs.</summary>
    public static int ComputeDiscountPercent(decimal price, decimal salePrice)
    {
        if (price <= 0m || salePrice >= price)
        {
            return 0;
        }

        return (int)Math.Round((price - salePrice) / price * 100m, MidpointRounding.AwayFromZero);
    }
}
