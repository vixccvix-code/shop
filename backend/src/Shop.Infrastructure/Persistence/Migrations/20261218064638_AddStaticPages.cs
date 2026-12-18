using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStaticPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "static_pages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    title_ar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    title_en = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    content_ar = table.Column<string>(type: "text", nullable: true),
                    content_en = table.Column<string>(type: "text", nullable: true),
                    is_published = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_static_pages", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "static_pages",
                columns: new[] { "id", "content_ar", "content_en", "created_at", "is_published", "slug", "title_ar", "title_en", "updated_at" },
                values: new object[,]
                {
                    { new Guid("0b7f2e3a-1c4d-4e5f-8a9b-0c1d2e3f4a01"), "نوصّل لكل محافظات مصر. الطلبات تُجهَّز خلال يوم عمل، والتوصيل من 2 إلى 5 أيام عمل حسب المحافظة. الدفع عند الاستلام.", null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "shipping", "الشحن والتوصيل", null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("0b7f2e3a-1c4d-4e5f-8a9b-0c1d2e3f4a02"), "يمكنك استبدال أو استرجاع المنتج خلال 14 يومًا من الاستلام، بشرط أن يكون بحالته الأصلية وبكامل ملحقاته. تواصل معنا لبدء الطلب.", null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "returns", "الاستبدال والاسترجاع", null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.CreateIndex(
                name: "ix_static_pages_slug",
                table: "static_pages",
                column: "slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "static_pages");
        }
    }
}
