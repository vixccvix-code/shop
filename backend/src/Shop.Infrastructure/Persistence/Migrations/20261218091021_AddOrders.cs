using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.Domain.Orders;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:banner_placement", "campaign,hero,promo_row")
                .Annotation("Npgsql:Enum:banner_token", "accent_soft,brand_soft,danger_soft,gradient_cool,gradient_warm,neutral_soft,success_soft,warning_soft")
                .Annotation("Npgsql:Enum:discount_type", "fixed,percent")
                .Annotation("Npgsql:Enum:link_type", "brand,category,none,page,product,url")
                .Annotation("Npgsql:Enum:order_status", "cancelled,confirmed,delivered,new,out_for_delivery,processing,returned")
                .Annotation("Npgsql:Enum:product_status", "draft,published")
                .Annotation("Npgsql:Enum:section_type", "brand_strip,campaign_banner,category_strip,hero_slider,html,product_carousel,promo_banner_row")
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

            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<OrderStatus>(type: "order_status", nullable: false, defaultValue: OrderStatus.New),
                    currency = table.Column<string>(type: "char(3)", nullable: false, defaultValue: "EGP"),
                    customer_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    customer_phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    customer_email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    area = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    address_line = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    payment_method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "cod"),
                    subtotal = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    discount_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 0m),
                    shipping_fee = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 0m),
                    total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    coupon_id = table.Column<Guid>(type: "uuid", nullable: true),
                    coupon_code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    internal_note = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orders", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "order_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sku = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    name_ar = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    name_en = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    image_url = table.Column<string>(type: "text", nullable: true),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    list_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    line_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_items", x => x.id);
                    table.CheckConstraint("ck_order_items_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_order_items_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "order_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_status = table.Column<OrderStatus>(type: "order_status", nullable: true),
                    to_status = table.Column<OrderStatus>(type: "order_status", nullable: false),
                    note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_status_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_order_status_history_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_order_items_order_id",
                table: "order_items",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_status_history_order_id",
                table: "order_status_history",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_order_number",
                table: "orders",
                column: "order_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_orders_phone",
                table: "orders",
                column: "customer_phone");

            migrationBuilder.CreateIndex(
                name: "ix_orders_status",
                table: "orders",
                columns: new[] { "status", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_items");

            migrationBuilder.DropTable(
                name: "order_status_history");

            migrationBuilder.DropTable(
                name: "orders");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:banner_placement", "campaign,hero,promo_row")
                .Annotation("Npgsql:Enum:banner_token", "accent_soft,brand_soft,danger_soft,gradient_cool,gradient_warm,neutral_soft,success_soft,warning_soft")
                .Annotation("Npgsql:Enum:discount_type", "fixed,percent")
                .Annotation("Npgsql:Enum:link_type", "brand,category,none,page,product,url")
                .Annotation("Npgsql:Enum:product_status", "draft,published")
                .Annotation("Npgsql:Enum:section_type", "brand_strip,campaign_banner,category_strip,hero_slider,html,product_carousel,promo_banner_row")
                .Annotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .Annotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal")
                .OldAnnotation("Npgsql:Enum:banner_placement", "campaign,hero,promo_row")
                .OldAnnotation("Npgsql:Enum:banner_token", "accent_soft,brand_soft,danger_soft,gradient_cool,gradient_warm,neutral_soft,success_soft,warning_soft")
                .OldAnnotation("Npgsql:Enum:discount_type", "fixed,percent")
                .OldAnnotation("Npgsql:Enum:link_type", "brand,category,none,page,product,url")
                .OldAnnotation("Npgsql:Enum:order_status", "cancelled,confirmed,delivered,new,out_for_delivery,processing,returned")
                .OldAnnotation("Npgsql:Enum:product_status", "draft,published")
                .OldAnnotation("Npgsql:Enum:section_type", "brand_strip,campaign_banner,category_strip,hero_slider,html,product_carousel,promo_banner_row")
                .OldAnnotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .OldAnnotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal");
        }
    }
}
