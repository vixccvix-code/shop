using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Shop.Domain.Catalog;
using Shop.Domain.Inventory;
using Shop.Domain.System;

namespace Shop.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef` can build the model without starting the API host
/// (the host deliberately refuses to start without a JWT signing key).
/// </summary>
public sealed class ShopDbContextFactory : IDesignTimeDbContextFactory<ShopDbContext>
{
    public ShopDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Port=5432;Database=shop_dev;Username=shop;Password=shop";

        var options = new DbContextOptionsBuilder<ShopDbContext>()
            .UseNpgsql(connectionString, ConfigureNpgsql)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ShopDbContext(options);
    }

    /// <summary>Shared with DependencyInjection so design time and runtime map the same enum types.</summary>
    public static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MapEnum<DiscountType>("discount_type");
        npgsql.MapEnum<ProductStatus>("product_status");
        npgsql.MapEnum<StockReason>("stock_reason");
        npgsql.MapEnum<StoreFont>("store_font");
        npgsql.MapEnum<Shop.Domain.Content.BannerPlacement>("banner_placement");
        npgsql.MapEnum<Shop.Domain.Content.BannerToken>("banner_token");
        npgsql.MapEnum<Shop.Domain.Content.LinkType>("link_type");
        npgsql.MapEnum<Shop.Domain.Content.SectionType>("section_type");
        npgsql.MapEnum<Shop.Domain.Orders.OrderStatus>("order_status");
    }
}
