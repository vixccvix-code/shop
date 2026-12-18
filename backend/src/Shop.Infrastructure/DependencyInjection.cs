using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;
using Shop.Domain.Inventory;
using Shop.Infrastructure.Identity;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Caching;
using Shop.Infrastructure.Spreadsheets;
using Shop.Infrastructure.Storage;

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
            // 07: discount_type, product_status and stock_reason are Postgres enums.
            .UseNpgsql(connectionString, ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ICatalogStructureRepository, CatalogStructureRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IAuditLogWriter, AuditLogWriter>();

        // T115: the store identity, its cache and the storefront revalidation.
        services.AddScoped<IStoreIdentityStore, StoreIdentityStore>();
        services.AddScoped<IStaticPageReader, StaticPageReader>();
        services.AddScoped<IContentRepository, ContentRepository>();
        services.AddScoped<Shop.Application.Shipping.IShippingRepository, ShippingRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<Shop.Application.Common.Interfaces.IReportsRepository, Shop.Application.Reports.ReportsRepository>();
        services.AddScoped<Shop.Application.Common.Interfaces.IStaticPageRepository, StaticPageRepository>();
        services.AddScoped<Shop.Application.Common.Interfaces.IStoreSettingsStore, StoreSettingsStore>();
        services.AddScoped<Shop.Application.Common.Interfaces.IStaffUserStore, StaffUserStore>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderNumberGenerator, OrderNumberGenerator>();
        services.AddScoped<SampleCatalogSeeder>();
        services.AddSingleton<ISettingsCache, MemorySettingsCache>();


        // T103: uploads. The local implementation stands in for MinIO/S3 behind IFileStorage (06 §3).
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<LocalFileStorage>();
        services.AddSingleton<IFileStorage>(provider => provider.GetRequiredService<LocalFileStorage>());
        services.AddSingleton<IFileStorageHealth>(provider => provider.GetRequiredService<LocalFileStorage>());
        services.AddSingleton<IImageProcessor, SkiaSharpImageProcessor>();

        // T111: the import queue and its readers.
        services.AddSingleton<IProductImportJobStore, InMemoryProductImportJobStore>();
        services.AddSingleton<IProductImportReader, ProductImportReader>();

        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 10;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<ShopDbContext>();

        // The signing key is validated at startup rather than read eagerly, so tests and any host
        // that configures it late still work, and a missing key fails loudly instead of silently.
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            // Also accept the flat JWT_SIGNING_KEY environment variable, which is the name
            // operations will set; the section binding alone would need Jwt__SigningKey.
            .PostConfigure(options =>
            {
                if (string.IsNullOrWhiteSpace(options.SigningKey))
                {
                    options.SigningKey = configuration["JWT_SIGNING_KEY"]
                        ?? Environment.GetEnvironmentVariable("JWT_SIGNING_KEY")
                        ?? string.Empty;
                }
            })
            .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey),
                "Jwt:SigningKey is not configured. Set JWT_SIGNING_KEY (or Jwt__SigningKey) - 01 §4 rule 9: no secrets in the repo.")
            .Validate(options => options.AccessTokenMinutes > 0, "Jwt:AccessTokenMinutes must be positive.")
            .ValidateOnStart();
        services.AddScoped<IIdentityService, IdentityService>();

        return services;
    }
}
