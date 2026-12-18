using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Content;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class BannerConfiguration : IEntityTypeConfiguration<Banner>
{
    public void Configure(EntityTypeBuilder<Banner> builder)
    {
        builder.ToTable("banners");
        builder.HasKey(banner => banner.Id);
        builder.Property(banner => banner.TitleAr).HasMaxLength(200);
        builder.Property(banner => banner.TitleEn).HasMaxLength(200);
        builder.Property(banner => banner.SubtitleAr).HasMaxLength(300);
        builder.Property(banner => banner.SubtitleEn).HasMaxLength(300);
        builder.Property(banner => banner.ButtonTextAr).HasMaxLength(60);
        builder.Property(banner => banner.ButtonTextEn).HasMaxLength(60);
        builder.Property(banner => banner.ImageDesktopUrl).IsRequired();
        builder.Property(banner => banner.BadgeTextAr).HasMaxLength(80);
        builder.Property(banner => banner.BadgeTextEn).HasMaxLength(80);
        builder.Property(banner => banner.LinkTarget).HasMaxLength(500);
        builder.Property(banner => banner.BgToken).HasColumnType("banner_token").HasDefaultValue(BannerToken.BrandSoft);
        builder.Property(banner => banner.BadgeToken).HasColumnType("banner_token").HasDefaultValue(BannerToken.DangerSoft);
        builder.Property(banner => banner.Placement).HasColumnType("banner_placement");
        builder.Property(banner => banner.LinkType).HasColumnType("link_type").HasDefaultValue(LinkType.None);
        builder.Property(banner => banner.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(banner => banner.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(banner => new { banner.Placement, banner.SortOrder })
            .HasDatabaseName("ix_banners_place")
            .HasFilter("is_deleted = false");
    }
}

public sealed class HomeSectionConfiguration : IEntityTypeConfiguration<HomeSection>
{
    public void Configure(EntityTypeBuilder<HomeSection> builder)
    {
        builder.ToTable("home_sections");
        builder.HasKey(section => section.Id);
        builder.Property(section => section.Type).HasColumnType("section_type");
        builder.Property(section => section.TitleAr).HasMaxLength(200);
        builder.Property(section => section.TitleEn).HasMaxLength(200);
        builder.Property(section => section.SeeAllLink).HasMaxLength(500);
        builder.Property(section => section.Config).HasColumnType("jsonb").HasDefaultValue("{}");
        builder.Property(section => section.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(section => section.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(section => section.SortOrder).HasDatabaseName("ix_home_sections_order");
    }
}

public sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("menu_items");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.MenuCode).HasMaxLength(30).IsRequired();
        builder.Property(item => item.LabelAr).HasMaxLength(120).IsRequired();
        builder.Property(item => item.LabelEn).HasMaxLength(120);
        builder.Property(item => item.LinkType).HasColumnType("link_type").HasDefaultValue(LinkType.Url);
        builder.Property(item => item.LinkTarget).HasMaxLength(500);
        builder.Property(item => item.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasOne(item => item.Parent)
            .WithMany(item => item.Children)
            .HasForeignKey(item => item.ParentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
