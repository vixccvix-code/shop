using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNormalizeArFunction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // BR-6: the SQL twin of Shop.Domain.Common.ArabicNormalizer. Both are pinned by the same
            // vectors in tests/testdata/arabic-normalization-vectors.json.
            // The diacritic class uses \uXXXX escapes (PostgreSQL ARE syntax); translate() takes the
            // characters themselves, because it does not interpret escapes.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION normalize_ar(input text)
                RETURNS text
                LANGUAGE sql
                IMMUTABLE
                PARALLEL SAFE
                AS $$
                    SELECT lower(
                        translate(
                            regexp_replace(
                                coalesce(input, ''),
                                '[\u064B-\u065F\u0670\u06D6-\u06ED\u0640]',
                                '',
                                'g'
                            ),
                            'أإآٱةى٠١٢٣٤٥٦٧٨٩۰۱۲۳۴۵۶۷۸۹',
                            'ااااهي01234567890123456789'
                        )
                    );
                $$;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS normalize_ar(text);");
        }
    }
}
