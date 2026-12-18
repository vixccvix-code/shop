using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Catalog;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("product_images");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Url).HasColumnType("text").IsRequired();
        builder.Property(x => x.ThumbUrl).HasColumnType("text");
        builder.Property(x => x.AltAr).HasMaxLength(250);
        builder.Property(x => x.AltEn).HasMaxLength(250);
        builder.Property(x => x.IsMain).HasDefaultValue(false);

        builder.HasIndex(x => new { x.ProductId, x.SortOrder });
    }
}
