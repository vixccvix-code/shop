using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.System;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class StoreIdentityConfiguration : IEntityTypeConfiguration<StoreIdentity>
{
    /// <summary>The seed row 11 §3 asks for, so an empty database still produces a working store.</summary>
    private static readonly DateTimeOffset SeededAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<StoreIdentity> builder)
    {
        builder.ToTable("store_identity", table =>
        {
            // 11 §3: one row only, enforced by the database rather than by convention.
            table.HasCheckConstraint("ck_store_identity_single_row", "id = 1");
            table.HasCheckConstraint("ck_store_identity_brand_color", "brand_color ~ '^#[0-9A-Fa-f]{6}$'");
        });

        builder.HasKey(identity => identity.Id);
        builder.Property(identity => identity.Id).ValueGeneratedNever();
        builder.Property(identity => identity.StoreNameAr).HasMaxLength(80).IsRequired();
        builder.Property(identity => identity.StoreNameEn).HasMaxLength(80);
        builder.Property(identity => identity.BrandColor).HasColumnType("char(7)").HasMaxLength(7).IsRequired();
        builder.Property(identity => identity.FontFamily).HasColumnType("store_font").IsRequired();
        builder.Property(identity => identity.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(identity => identity.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasData(new StoreIdentity
        {
            Id = StoreIdentity.SingletonId,
            StoreNameAr = "متجري",
            StoreNameEn = null,
            BrandColor = StoreIdentity.DefaultBrandColor,
            FontFamily = StoreFont.Cairo,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        });
    }
}
