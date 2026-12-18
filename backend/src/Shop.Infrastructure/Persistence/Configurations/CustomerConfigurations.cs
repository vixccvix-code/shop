using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Customers;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class CustomerAddressConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("customer_addresses");
        builder.HasKey(address => address.Id);
        builder.Property(address => address.Label).HasMaxLength(60);
        builder.Property(address => address.FullName).HasMaxLength(150).IsRequired();
        builder.Property(address => address.Phone).HasMaxLength(20).IsRequired();
        builder.Property(address => address.City).HasMaxLength(100).IsRequired();
        builder.Property(address => address.Area).HasMaxLength(100);
        builder.Property(address => address.AddressLine).HasMaxLength(400).IsRequired();
        builder.Property(address => address.IsDefault).HasDefaultValue(false);
        builder.Property(address => address.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(address => address.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(address => address.UserId).HasDatabaseName("ix_addr_user");
    }
}

public sealed class WishlistEntryConfiguration : IEntityTypeConfiguration<WishlistEntry>
{
    public void Configure(EntityTypeBuilder<WishlistEntry> builder)
    {
        builder.ToTable("wishlists");
        builder.HasKey(entry => new { entry.UserId, entry.ProductId });
        builder.Property(entry => entry.CreatedAt).HasDefaultValueSql("now()");
    }
}
