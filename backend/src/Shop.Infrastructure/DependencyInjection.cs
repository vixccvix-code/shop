using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Domain.Catalog;
using Shop.Domain.Inventory;
using Shop.Infrastructure.Identity;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Infrastructure services: EF Core (Npgsql, snake_case naming), Identity with Guid keys.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default") ?? string.Empty;

        services.AddDbContext<ShopDbContext>(options => options
            .UseNpgsql(connectionString, npgsql =>
            {
                // 07: discount_type, product_status and stock_reason are Postgres enums.
                npgsql.MapEnum<DiscountType>("discount_type");
                npgsql.MapEnum<ProductStatus>("product_status");
                npgsql.MapEnum<StockReason>("stock_reason");
            })
            .UseSnakeCaseNamingConvention());

        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 10;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<ShopDbContext>();

        return services;
    }
}
