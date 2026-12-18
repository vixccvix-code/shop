using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Catalog;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Sku).HasMaxLength(60).IsRequired();
        builder.HasIndex(x => x.Sku).IsUnique();
        builder.Property(x => x.Barcode).HasMaxLength(60);
        builder.Property(x => x.NameAr).HasMaxLength(250).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(250);
        builder.Property(x => x.Slug).HasMaxLength(280).IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();

        builder.Property(x => x.ShortDescAr).HasMaxLength(500);
        builder.Property(x => x.ShortDescEn).HasMaxLength(500);
        builder.Property(x => x.DescriptionAr).HasColumnType("text");
        builder.Property(x => x.DescriptionEn).HasColumnType("text");

        // 02 §US-S5 specifications tab, stored as jsonb (07: products.specifications).
        var specifications = builder.Property(x => x.Specifications)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb")
            .HasConversion(
                value => JsonSerializer.Serialize(value, JsonOptions),
                json => JsonSerializer.Deserialize<List<ProductSpecification>>(json, JsonOptions) ?? new List<ProductSpecification>());

        specifications.Metadata.SetValueComparer(new ValueComparer<List<ProductSpecification>>(
            (left, right) => JsonSerializer.Serialize(left, JsonOptions) == JsonSerializer.Serialize(right, JsonOptions),
            value => JsonSerializer.Serialize(value, JsonOptions).GetHashCode(),
            value => JsonSerializer.Deserialize<List<ProductSpecification>>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions)!));

        builder.Property(x => x.Price).HasColumnType("numeric(12,2)");
        builder.Property(x => x.DiscountValue).HasColumnType("numeric(12,2)");
        builder.Property(x => x.SalePrice).HasColumnType("numeric(12,2)");
        builder.Property(x => x.LowStockThreshold).HasDefaultValue(5);
        builder.Property(x => x.SalesCount).HasDefaultValue(0);
        builder.Property(x => x.Status).HasDefaultValue(ProductStatus.Draft);
        builder.Property(x => x.SeoTitle).HasMaxLength(200);
        builder.Property(x => x.SeoDescription).HasMaxLength(400);
        builder.Property(x => x.SearchText).HasColumnType("text").IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsDeleted).HasDefaultValue(false);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId);
        builder.HasIndex(x => x.BrandId);
        builder.HasIndex(x => x.Status).HasFilter("is_deleted = false");
        builder.HasIndex(x => x.SalePrice);

        // 06 §3: xmin as the concurrency token on products, so two admins cannot overwrite each other.
        // Npgsql 10 exposes it as a shadow property rather than the old UseXminAsConcurrencyToken helper.
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        builder.HasMany(x => x.Images)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Categories)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Tags)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
