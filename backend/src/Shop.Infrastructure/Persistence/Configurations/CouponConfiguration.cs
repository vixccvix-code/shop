using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Promotions;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("coupons");
        builder.HasKey(coupon => coupon.Id);
        builder.Property(coupon => coupon.Code).HasMaxLength(40).IsRequired();
        builder.HasIndex(coupon => coupon.Code).IsUnique();
        builder.Property(coupon => coupon.Type).HasColumnType("discount_type");
        builder.Property(coupon => coupon.Value).HasPrecision(12, 2);
        builder.Property(coupon => coupon.MinSubtotal).HasPrecision(12, 2);
        builder.Property(coupon => coupon.MaxDiscount).HasPrecision(12, 2);
        builder.Property(coupon => coupon.UsedCount).HasDefaultValue(0);
        builder.Property(coupon => coupon.IsActive).HasDefaultValue(true);
        builder.Property(coupon => coupon.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(coupon => coupon.UpdatedAt).HasDefaultValueSql("now()");
    }
}
