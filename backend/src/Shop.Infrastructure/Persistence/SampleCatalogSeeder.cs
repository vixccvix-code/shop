using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Domain.Catalog;
using Shop.Domain.Content;

namespace Shop.Infrastructure.Persistence;

/// <summary>
/// SAMPLE DATA, not test scaffolding: a small presentable catalog so a fresh clone looks like a shop
/// rather than an empty admin. Every row is marked by the SAMPLE- SKU prefix and the sample- slug
/// prefix, so it can be found and deleted in one statement when the owner starts entering real products.
/// See database/SAMPLE-DATA.md for that statement.
/// </summary>
public sealed class SampleCatalogSeeder(ShopDbContext database, ILogger<SampleCatalogSeeder> logger)
{
    private static readonly DateTimeOffset SeededAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        // The three parts are guarded separately, so a database that has one of them still gets the others
        // without duplicating what is already there.
        var hasProducts = await database.Products.AnyAsync(product => !product.IsDeleted, cancellationToken);
        var hasHomepage = await database.HomeSections.AnyAsync(cancellationToken);
        var hasMenus = await database.MenuItems.AnyAsync(cancellationToken);

        if (hasProducts && hasHomepage && hasMenus)
        {
            return;
        }

        if (!hasMenus)
        {
            AddMenus(database);
            await database.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Sample menus seeded.");
        }

        if (hasProducts && hasHomepage)
        {
            return;
        }

        // A catalog that is already there but no homepage: add just the homepage.
        if (hasProducts)
        {
            AddHomepage(database);
            await database.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Sample homepage seeded.");
            return;
        }

        logger.LogInformation("Seeding the sample catalog: sample categories, a brand and four products.");

        var clothing = new Category
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000001"),
            NameAr = "ملابس",
            NameEn = "Clothing",
            Slug = "sample-clothing",
            SortOrder = 1,
            IsActive = true,
            ShowInMenu = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        var accessories = new Category
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000002"),
            NameAr = "إكسسوارات",
            NameEn = "Accessories",
            Slug = "sample-accessories",
            SortOrder = 2,
            IsActive = true,
            ShowInMenu = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        var tshirts = new Category
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000003"),
            ParentId = clothing.Id,
            NameAr = "تي شيرتات",
            NameEn = "T-shirts",
            Slug = "sample-tshirts",
            SortOrder = 1,
            IsActive = true,
            ShowInMenu = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        var trousers = new Category
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000004"),
            ParentId = clothing.Id,
            NameAr = "بناطيل",
            NameEn = "Trousers",
            Slug = "sample-trousers",
            SortOrder = 2,
            IsActive = true,
            ShowInMenu = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        var bags = new Category
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000005"),
            ParentId = accessories.Id,
            NameAr = "شنط",
            NameEn = "Bags",
            Slug = "sample-bags",
            SortOrder = 1,
            IsActive = true,
            ShowInMenu = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        var brand = new Brand
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000101"),
            NameAr = "بيت القطن",
            NameEn = "Cotton House",
            Slug = "sample-cotton-house",
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        database.Categories.AddRange(clothing, accessories, tshirts, trousers, bags);
        database.Brands.Add(brand);

        AddProduct(
            database,
            new Product
            {
                Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000201"),
                Sku = "SAMPLE-TS-001",
                NameAr = "تي شيرت قطن أبيض",
                NameEn = "White cotton t-shirt",
                Slug = "sample-white-cotton-tee",
                BrandId = brand.Id,
                ShortDescAr = "قطن مصري 100%، قصّة مريحة، مناسب للاستخدام اليومي.",
                DescriptionAr = "تي شيرت من القطن المصري الخالص، بقصّة مستقيمة مريحة وأكمام قصيرة. القماش سميك بما يكفي ليبقى شكله بعد الغسيل، وناعم على الجلد في نفس الوقت. متوفر من مقاس S إلى XXL.",
                Specifications =
                [
                    new ProductSpecification { LabelAr = "الخامة", ValueAr = "قطن 100%" },
                    new ProductSpecification { LabelAr = "القصّة", ValueAr = "مستقيمة" },
                    new ProductSpecification { LabelAr = "بلد الصنع", ValueAr = "مصر" }
                ],
                Price = 450m,
                DiscountType = DiscountType.Percent,
                DiscountValue = 20m,
                SalePrice = 360m,
                StockQty = 40,
                LowStockThreshold = 5,
                Status = ProductStatus.Published,
                IsFeatured = true,
                SalesCount = 32,
                SeoTitle = "تي شيرت قطن أبيض — بيت القطن",
                SeoDescription = "تي شيرت قطن مصري 100% بقصّة مريحة، متوفر بمقاسات متعددة.",
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            },
            tshirts.Id,
            "seed/tee-white.webp");

        AddProduct(
            database,
            new Product
            {
                Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000202"),
                Sku = "SAMPLE-TS-002",
                NameAr = "تي شيرت قطن أسود",
                NameEn = "Black cotton t-shirt",
                Slug = "sample-black-cotton-tee",
                BrandId = brand.Id,
                ShortDescAr = "نفس القصّة المريحة بلون أسود ثابت لا يبهت.",
                DescriptionAr = "تي شيرت قطن أسود بصبغة ثابتة تحافظ على لونها بعد الغسيل المتكرر. القصّة نفسها التي نستخدمها في التيشيرت الأبيض، بنفس الخامة المصرية.",
                Specifications =
                [
                    new ProductSpecification { LabelAr = "الخامة", ValueAr = "قطن 100%" },
                    new ProductSpecification { LabelAr = "اللون", ValueAr = "أسود" },
                    new ProductSpecification { LabelAr = "بلد الصنع", ValueAr = "مصر" }
                ],
                Price = 450m,
                SalePrice = 450m,
                StockQty = 4,
                LowStockThreshold = 5,
                Status = ProductStatus.Published,
                SalesCount = 18,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            },
            tshirts.Id,
            "seed/tee-black.webp");

        AddProduct(
            database,
            new Product
            {
                Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000203"),
                Sku = "SAMPLE-TR-001",
                NameAr = "بنطلون قماش بيج",
                NameEn = "Beige chino trousers",
                Slug = "sample-beige-chinos",
                BrandId = brand.Id,
                ShortDescAr = "قماش قطني متين، مناسب للعمل والخروج.",
                DescriptionAr = "بنطلون تشينو من قماش قطني متين بلون بيج هادئ. جيوب أمامية وخلفية، وحزام داخلي مريح. يُغسل في الغسالة على درجة حرارة منخفضة.",
                Specifications =
                [
                    new ProductSpecification { LabelAr = "الخامة", ValueAr = "قطن 98%، إيلاستين 2%" },
                    new ProductSpecification { LabelAr = "اللون", ValueAr = "بيج" },
                    new ProductSpecification { LabelAr = "الغسيل", ValueAr = "غسيل آلي بارد" }
                ],
                Price = 690m,
                DiscountType = DiscountType.Percent,
                DiscountValue = 15m,
                SalePrice = 586.5m,
                StockQty = 22,
                LowStockThreshold = 5,
                Status = ProductStatus.Published,
                SalesCount = 9,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            },
            trousers.Id,
            "seed/trousers-beige.webp");

        AddProduct(
            database,
            new Product
            {
                Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000204"),
                Sku = "SAMPLE-BG-001",
                NameAr = "شنطة كتان طبيعي",
                NameEn = "Natural canvas tote",
                Slug = "sample-canvas-tote",
                BrandId = brand.Id,
                ShortDescAr = "شنطة كتان واسعة بحمّالة قوية، تكفي اللابتوب والأغراض اليومية.",
                DescriptionAr = "شنطة من الكتان الطبيعي بحمّالة مقواة تتحمل الاستخدام اليومي. جيب داخلي صغير للمفاتيح والموبايل، وقاعدة مسطحة تجعلها تقف منتصبة.",
                Specifications =
                [
                    new ProductSpecification { LabelAr = "الخامة", ValueAr = "كتان طبيعي" },
                    new ProductSpecification { LabelAr = "المقاس", ValueAr = "38 × 42 سم" },
                    new ProductSpecification { LabelAr = "الجيوب", ValueAr = "جيب داخلي واحد" }
                ],
                Price = 320m,
                SalePrice = 320m,
                StockQty = 60,
                LowStockThreshold = 10,
                Status = ProductStatus.Published,
                SalesCount = 45,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            },
            bags.Id,
            "seed/tote-canvas.webp");

        AddHomepage(database);
        await database.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Sample catalog seeded.");
    }

    /// <summary>
    /// A homepage that shows something: two hero banners, a promo row and a carousel of the newest
    /// products. Also sample data, also removable with the statement in database/SAMPLE-DATA.md.
    /// </summary>
    private static void AddHomepage(ShopDbContext database)
    {
        var heroTees = new Banner
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000301"),
            TitleAr = "قطن مصري 100%",
            SubtitleAr = "تي شيرتات وبناطيل بأسعار تبدأ من 320 ج.م",
            ButtonTextAr = "تسوق الآن",
            ImageDesktopUrl = "/uploads/seed/banners/hero-tees.webp",
            ImageMobileUrl = "/uploads/seed/banners/hero-tees-mobile.webp",
            BgToken = BannerToken.GradientCool,
            BadgeTextAr = "خصم حتى 20%",
            BadgeToken = BannerToken.DangerSoft,
            Placement = BannerPlacement.Hero,
            LinkType = LinkType.Url,
            LinkTarget = "/c/sample-tshirts",
            SortOrder = 0,
            IsActive = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        var heroBags = new Banner
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000302"),
            TitleAr = "شنط كتان طبيعي",
            SubtitleAr = "خفيفة وقوية، تكفي أغراضك اليومية",
            ButtonTextAr = "اكتشف الشنط",
            ImageDesktopUrl = "/uploads/seed/banners/hero-bags.webp",
            ImageMobileUrl = "/uploads/seed/banners/hero-bags-mobile.webp",
            BgToken = BannerToken.SuccessSoft,
            BadgeTextAr = "وصل حديثًا",
            BadgeToken = BannerToken.WarningSoft,
            Placement = BannerPlacement.Hero,
            LinkType = LinkType.Url,
            LinkTarget = "/c/sample-bags",
            SortOrder = 1,
            IsActive = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        var promo = new Banner
        {
            Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000303"),
            TitleAr = "عروض نهاية الأسبوع",
            SubtitleAr = "على البناطيل والتيشيرتات",
            ButtonTextAr = "تسوق العروض",
            ImageDesktopUrl = "/uploads/seed/banners/hero-bags.webp",
            BgToken = BannerToken.AccentSoft,
            BadgeTextAr = "لفترة محدودة",
            BadgeToken = BannerToken.DangerSoft,
            Placement = BannerPlacement.PromoRow,
            LinkType = LinkType.Url,
            LinkTarget = "/c/sample-trousers",
            SortOrder = 0,
            IsActive = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        database.Banners.AddRange(heroTees, heroBags, promo);

        database.HomeSections.AddRange(
            new HomeSection
            {
                Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000401"),
                Type = SectionType.HeroSlider,
                TitleAr = "عروض الأسبوع",
                Config = $"{{\"bannerIds\":[\"{heroTees.Id}\",\"{heroBags.Id}\"],\"autoplayMs\":5000}}",
                SortOrder = 0,
                IsVisible = true,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            },
            new HomeSection
            {
                Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000402"),
                Type = SectionType.PromoBannerRow,
                TitleAr = "عروض مختارة",
                Config = $"{{\"bannerIds\":[\"{promo.Id}\"]}}",
                SortOrder = 1,
                IsVisible = true,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            },
            new HomeSection
            {
                Id = Guid.Parse("5a1f0000-0000-4000-8000-000000000403"),
                Type = SectionType.ProductCarousel,
                TitleAr = "الأكثر مبيعًا",
                SeeAllLink = "/new",
                Config = "{\"source\":\"best_selling\",\"limit\":8}",
                SortOrder = 2,
                IsVisible = true,
                CreatedAt = SeededAt,
                UpdatedAt = SeededAt
            });
    }

    /// <summary>The header and footer menus the storefront renders (T306), also sample data.</summary>
    private static void AddMenus(ShopDbContext database)
    {
        MenuItem Item(string code, string label, string linkType, string target, int order) => new()
        {
            Id = Guid.NewGuid(),
            MenuCode = code,
            LabelAr = label,
            LinkType = Enum.Parse<LinkType>(linkType, ignoreCase: true),
            LinkTarget = target,
            SortOrder = order,
            IsActive = true,
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt
        };

        database.MenuItems.AddRange(
            Item("header", "عروض اليوم", "url", "/c/sample-tshirts?onSale=true", 0),
            Item("header", "وصل حديثًا", "url", "/new", 1),
            Item("footer_1", "التوصيل", "page", "shipping", 0),
            Item("footer_1", "الاستبدال والاسترجاع", "page", "returns", 1),
            Item("footer_2", "كل التيشيرتات", "category", "sample-tshirts", 0),
            Item("footer_2", "الشنط", "category", "sample-bags", 1));
    }

    private static void AddProduct(ShopDbContext database, Product product, Guid categoryId, string imagePath)
    {
        // BR-6: the search text is what the trigram index reads, so the sample rows carry it too.
        product.SearchText = ProductSearchText.Build(product.NameAr, product.NameEn, "بيت القطن", product.Sku);

        product.Categories.Add(new ProductCategory { ProductId = product.Id, CategoryId = categoryId, IsPrimary = true });
        product.Images.Add(new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            Url = $"/uploads/{imagePath}",
            ThumbUrl = $"/uploads/{imagePath}",
            IsMain = true,
            SortOrder = 0
        });

        database.Products.Add(product);
    }
}
