using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Inventory;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Note).HasMaxLength(300);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

        builder.HasOne<Shop.Domain.Catalog.Product>()
            .WithMany()
            .HasForeignKey(x => x.ProductId);

        builder.HasIndex(x => new { x.ProductId, x.CreatedAt }).IsDescending(false, true);
    }
}
