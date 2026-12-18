using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Catalog;
using Shop.Domain.Inventory;
using Shop.Domain.Content;
using Shop.Domain.Customers;
using Shop.Domain.Orders;
using Shop.Domain.Promotions;
using Shop.Domain.Settings;
using Shop.Domain.System;
using Shop.Infrastructure.Identity;

namespace Shop.Infrastructure.Persistence;

public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options)
    : IdentityDbContext<AppUser, AppRole, Guid>(options)
{
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<Brand> Brands => Set<Brand>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<StoreIdentity> StoreIdentities => Set<StoreIdentity>();

    public DbSet<StaticPage> StaticPages => Set<StaticPage>();

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    public DbSet<Banner> Banners => Set<Banner>();

    public DbSet<HomeSection> HomeSections => Set<HomeSection>();

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<ShippingZone> ShippingZones => Set<ShippingZone>();

    public DbSet<StoreSetting> StoreSettings => Set<StoreSetting>();

    public DbSet<Coupon> Coupons => Set<Coupon>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();

    public DbSet<Shop.Infrastructure.Identity.PasswordResetToken> PasswordResetTokens => Set<Shop.Infrastructure.Identity.PasswordResetToken>();

    public DbSet<WishlistEntry> Wishlist => Set<WishlistEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Postgres enum types are mapped in DependencyInjection (MapEnum); registering them here
        // as well would create a second, schema-qualified copy of each type.

        builder.ApplyConfigurationsFromAssembly(typeof(ShopDbContext).Assembly);

        // BR-7: Identity tables use the names in specs/07-data-model.sql, not AspNet*.
        builder.Entity<AppUser>().ToTable("users");
        builder.Entity<AppRole>().ToTable("roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");

        builder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("role_permissions");
            entity.HasKey(x => new { x.RoleId, x.Permission });
            entity.Property(x => x.Permission).HasMaxLength(80);
            entity.HasOne<AppRole>()
                .WithMany()
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AppRole>().HasData(SeedData.Roles);
        builder.Entity<RolePermission>().HasData(SeedData.RolePermissions);
    }
}
