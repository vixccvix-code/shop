using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Orders;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.OrderNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(order => order.OrderNumber).IsUnique();
        builder.Property(order => order.Status).HasColumnType("order_status").HasDefaultValue(OrderStatus.New);
        builder.Property(order => order.Currency).HasColumnType("char(3)").HasDefaultValue("EGP");
        builder.Property(order => order.CustomerName).HasMaxLength(150).IsRequired();
        builder.Property(order => order.CustomerPhone).HasMaxLength(20).IsRequired();
        builder.Property(order => order.CustomerEmail).HasMaxLength(200);
        builder.Property(order => order.City).HasMaxLength(100).IsRequired();
        builder.Property(order => order.Area).HasMaxLength(100);
        builder.Property(order => order.AddressLine).HasMaxLength(400).IsRequired();
        builder.Property(order => order.Notes).HasMaxLength(500);
        builder.Property(order => order.PaymentMethod).HasMaxLength(20).HasDefaultValue("cod");
        builder.Property(order => order.Subtotal).HasPrecision(12, 2);
        builder.Property(order => order.DiscountTotal).HasPrecision(12, 2).HasDefaultValue(0m);
        builder.Property(order => order.ShippingFee).HasPrecision(12, 2).HasDefaultValue(0m);
        builder.Property(order => order.Total).HasPrecision(12, 2);
        builder.Property(order => order.CouponCode).HasMaxLength(40);
        builder.Property(order => order.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(order => order.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(order => new { order.Status, order.CreatedAt }).HasDatabaseName("ix_orders_status");
        builder.HasIndex(order => order.CustomerPhone).HasDatabaseName("ix_orders_phone");
        // 07 line 409 names this one and it was missing: the account page reads a customer's orders by user id,
        // and without it that read is a sequential scan of every order the shop has ever taken.
        builder.HasIndex(order => order.UserId).HasDatabaseName("ix_orders_user");

        builder.HasMany(order => order.Items).WithOne().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(order => order.History).WithOne().HasForeignKey(entry => entry.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Sku).HasMaxLength(60).IsRequired();
        builder.Property(item => item.NameAr).HasMaxLength(250).IsRequired();
        builder.Property(item => item.NameEn).HasMaxLength(250);
        builder.Property(item => item.UnitPrice).HasPrecision(12, 2);
        builder.Property(item => item.ListPrice).HasPrecision(12, 2);
        builder.Property(item => item.LineTotal).HasPrecision(12, 2);
        builder.ToTable(table => table.HasCheckConstraint("ck_order_items_quantity", "quantity > 0"));
    }
}

public sealed class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("order_status_history");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.FromStatus).HasColumnType("order_status");
        builder.Property(entry => entry.ToStatus).HasColumnType("order_status");
        builder.Property(entry => entry.Note).HasMaxLength(300);
        builder.Property(entry => entry.CreatedAt).HasDefaultValueSql("now()");
    }
}
