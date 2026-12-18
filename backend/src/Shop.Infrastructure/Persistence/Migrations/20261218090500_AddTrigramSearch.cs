using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations;

/// <summary>
/// 07 lines 6 and 175: the pg_trgm extension and the trigram index over products.search_text. This is
/// what makes BR-6's normalised search a real search rather than a scan; the extension is part of the
/// stack's PostgreSQL (17 with contrib), so the migration ships both statements.
/// </summary>
[DbContext(typeof(ShopDbContext))]
[Migration("20261218090500_AddTrigramSearch")]
public partial class AddTrigramSearch : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
        migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS ix_products_search ON products USING gin (search_text gin_trgm_ops);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP INDEX IF EXISTS ix_products_search;");
    }
}
