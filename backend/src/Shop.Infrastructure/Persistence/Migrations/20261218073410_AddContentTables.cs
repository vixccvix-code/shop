using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.Domain.Content;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContentTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:banner_placement", "campaign,hero,promo_row")
                .Annotation("Npgsql:Enum:banner_token", "accent_soft,brand_soft,danger_soft,gradient_cool,gradient_warm,neutral_soft,success_soft,warning_soft")
                .Annotation("Npgsql:Enum:discount_type", "fixed,percent")
                .Annotation("Npgsql:Enum:link_type", "brand,category,none,page,product,url")
                .Annotation("Npgsql:Enum:product_status", "draft,published")
                .Annotation("Npgsql:Enum:section_type", "brand_strip,campaign_banner,category_strip,hero_slider,html,product_carousel,promo_banner_row")
                .Annotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .Annotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal")
                .OldAnnotation("Npgsql:Enum:discount_type", "fixed,percent")
                .OldAnnotation("Npgsql:Enum:product_status", "draft,published")
                .OldAnnotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .OldAnnotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal");

            migrationBuilder.CreateTable(
                name: "banners",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title_ar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    title_en = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    subtitle_ar = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    subtitle_en = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    button_text_ar = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    button_text_en = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    image_desktop_url = table.Column<string>(type: "text", nullable: false),
                    image_mobile_url = table.Column<string>(type: "text", nullable: true),
                    bg_token = table.Column<BannerToken>(type: "banner_token", nullable: false, defaultValue: BannerToken.BrandSoft),
                    badge_text_ar = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    badge_text_en = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    badge_token = table.Column<BannerToken>(type: "banner_token", nullable: false, defaultValue: BannerToken.DangerSoft),
                    placement = table.Column<BannerPlacement>(type: "banner_placement", nullable: false),
                    link_type = table.Column<LinkType>(type: "link_type", nullable: false, defaultValue: LinkType.None),
                    link_target = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_banners", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "home_sections",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<SectionType>(type: "section_type", nullable: false),
                    title_ar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    title_en = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    see_all_link = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    config = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_visible = table.Column<bool>(type: "boolean", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_home_sections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "menu_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    menu_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    label_ar = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    label_en = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    link_type = table.Column<LinkType>(type: "link_type", nullable: false, defaultValue: LinkType.Url),
                    link_target = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_menu_items_menu_items_parent_id",
                        column: x => x.parent_id,
                        principalTable: "menu_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_banners_place",
                table: "banners",
                columns: new[] { "placement", "sort_order" },
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_home_sections_order",
                table: "home_sections",
                column: "sort_order");

            migrationBuilder.CreateIndex(
                name: "ix_menu_items_parent_id",
                table: "menu_items",
                column: "parent_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "banners");

            migrationBuilder.DropTable(
                name: "home_sections");

            migrationBuilder.DropTable(
                name: "menu_items");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:discount_type", "fixed,percent")
                .Annotation("Npgsql:Enum:product_status", "draft,published")
                .Annotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .Annotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal")
                .OldAnnotation("Npgsql:Enum:banner_placement", "campaign,hero,promo_row")
                .OldAnnotation("Npgsql:Enum:banner_token", "accent_soft,brand_soft,danger_soft,gradient_cool,gradient_warm,neutral_soft,success_soft,warning_soft")
                .OldAnnotation("Npgsql:Enum:discount_type", "fixed,percent")
                .OldAnnotation("Npgsql:Enum:link_type", "brand,category,none,page,product,url")
                .OldAnnotation("Npgsql:Enum:product_status", "draft,published")
                .OldAnnotation("Npgsql:Enum:section_type", "brand_strip,campaign_banner,category_strip,hero_slider,html,product_carousel,promo_banner_row")
                .OldAnnotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .OldAnnotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal");
        }
    }
}
