using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.Domain.System;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:discount_type", "fixed,percent")
                .Annotation("Npgsql:Enum:product_status", "draft,published")
                .Annotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .Annotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal")
                .OldAnnotation("Npgsql:Enum:discount_type", "fixed,percent")
                .OldAnnotation("Npgsql:Enum:product_status", "draft,published")
                .OldAnnotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return");

            migrationBuilder.CreateTable(
                name: "store_identity",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    store_name_ar = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    store_name_en = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    logo_url = table.Column<string>(type: "text", nullable: true),
                    logo_square_url = table.Column<string>(type: "text", nullable: true),
                    favicon_url = table.Column<string>(type: "text", nullable: true),
                    brand_color = table.Column<string>(type: "char(7)", maxLength: 7, nullable: false),
                    font_family = table.Column<StoreFont>(type: "store_font", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_store_identity", x => x.id);
                    table.CheckConstraint("ck_store_identity_brand_color", "brand_color ~ '^#[0-9A-Fa-f]{6}$'");
                    table.CheckConstraint("ck_store_identity_single_row", "id = 1");
                });

            migrationBuilder.InsertData(
                table: "store_identity",
                columns: new[] { "id", "brand_color", "created_at", "favicon_url", "font_family", "logo_square_url", "logo_url", "store_name_ar", "store_name_en", "updated_at" },
                values: new object[] { (short)1, "#1F57BE", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, StoreFont.Cairo, null, null, "متجري", null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "store_identity");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:discount_type", "fixed,percent")
                .Annotation("Npgsql:Enum:product_status", "draft,published")
                .Annotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .OldAnnotation("Npgsql:Enum:discount_type", "fixed,percent")
                .OldAnnotation("Npgsql:Enum:product_status", "draft,published")
                .OldAnnotation("Npgsql:Enum:stock_reason", "correction,import,manual,order,order_cancel,return")
                .OldAnnotation("Npgsql:Enum:store_font", "cairo,ibm_plex_sans_arabic,tajawal");
        }
    }
}
