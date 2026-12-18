using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Settings;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class ShippingZoneConfiguration : IEntityTypeConfiguration<ShippingZone>
{
    public void Configure(EntityTypeBuilder<ShippingZone> builder)
    {
        builder.ToTable("shipping_zones");
        builder.HasKey(zone => zone.Id);
        builder.Property(zone => zone.City).HasMaxLength(100).IsRequired();
        builder.Property(zone => zone.Area).HasMaxLength(100);
        builder.Property(zone => zone.Fee).HasPrecision(12, 2).HasDefaultValue(0m);
        builder.Property(zone => zone.EtaTextAr).HasMaxLength(100);
        builder.Property(zone => zone.EtaTextEn).HasMaxLength(100);
        builder.Property(zone => zone.IsActive).HasDefaultValue(true);
        builder.Property(zone => zone.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(zone => zone.UpdatedAt).HasDefaultValueSql("now()");
    }
}

public sealed class StoreSettingConfiguration : IEntityTypeConfiguration<StoreSetting>
{
    public void Configure(EntityTypeBuilder<StoreSetting> builder)
    {
        builder.ToTable("store_settings");
        builder.HasKey(setting => setting.Key);
        builder.Property(setting => setting.Key).HasMaxLength(80);
        builder.Property(setting => setting.Value).HasColumnType("jsonb").IsRequired();
        builder.Property(setting => setting.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(setting => setting.UpdatedAt).HasDefaultValueSql("now()");
    }
}
