using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations;

/// <summary>
/// 07 line 37: CREATE SEQUENCE order_number_seq START 1. The orders migration created the tables but EF
/// does not model sequences here, so the sequence 07 defines gets its own migration rather than a number
/// built from a count — a count repeats itself the moment two orders arrive together.
/// </summary>
[DbContext(typeof(ShopDbContext))]
[Migration("20261218091700_AddOrderNumberSequence")]
public partial class AddOrderNumberSequence : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("CREATE SEQUENCE IF NOT EXISTS order_number_seq START 1;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP SEQUENCE IF EXISTS order_number_seq;");
    }
}
