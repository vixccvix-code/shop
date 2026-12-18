using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Content;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class StaticPageConfiguration : IEntityTypeConfiguration<StaticPage>
{
    private static readonly DateTimeOffset SeededAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<StaticPage> builder)
    {
        builder.ToTable("static_pages");
        builder.HasKey(page => page.Id);
        builder.Property(page => page.Slug).HasMaxLength(120).IsRequired();
        builder.HasIndex(page => page.Slug).IsUnique();
        builder.Property(page => page.TitleAr).HasMaxLength(200).IsRequired();
        builder.Property(page => page.TitleEn).HasMaxLength(200);
        builder.Property(page => page.IsPublished).HasDefaultValue(true);
        builder.Property(page => page.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(page => page.UpdatedAt).HasDefaultValueSql("now()");

        // The two pages the product page's third tab needs, so it has something honest to show on a fresh
        // database. T504 owns editing them.
        builder.HasData(
            new StaticPage
            {
                Id = Guid.Parse("0b7f2e3a-1c4d-4e5f-8a9b-0c1d2e3f4a01"),
                Slug = "shipping",
                TitleAr = "الشحن والتوصيل",
                ContentAr = "نوصّل لكل محافظات مصر. الطلبات تُجهَّز خلال يوم عمل، والتوصيل من 2 إلى 5 أيام عمل حسب المحافظة. الدفع عند الاستلام.",
                IsPublished = true,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            },
            new StaticPage
            {
                Id = Guid.Parse("0b7f2e3a-1c4d-4e5f-8a9b-0c1d2e3f4a02"),
                Slug = "returns",
                TitleAr = "الاستبدال والاسترجاع",
                ContentAr = "يمكنك استبدال أو استرجاع المنتج خلال 14 يومًا من الاستلام، بشرط أن يكون بحالته الأصلية وبكامل ملحقاته. تواصل معنا لبدء الطلب.",
                IsPublished = true,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            });
    }
}
