using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocumentSearchApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFullTextIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create Full-Text Catalog (must run outside transaction)
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.fulltext_catalogs WHERE name = 'DocumentsCatalog')
                BEGIN
                    CREATE FULLTEXT CATALOG DocumentsCatalog AS DEFAULT;
                END
            ", suppressTransaction: true);

            // Create Full-Text Index on Title and Content columns (must run outside transaction)
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('Documents'))
                BEGIN
                    CREATE FULLTEXT INDEX ON Documents(Title, Content)
                    KEY INDEX PK_Documents
                    ON DocumentsCatalog
                    WITH STOPLIST = SYSTEM, CHANGE_TRACKING AUTO;
                END
            ", suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('Documents'))
                BEGIN
                    DROP FULLTEXT INDEX ON Documents;
                END
            ", suppressTransaction: true);

            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.fulltext_catalogs WHERE name = 'DocumentsCatalog')
                BEGIN
                    DROP FULLTEXT CATALOG DocumentsCatalog;
                END
            ", suppressTransaction: true);
        }
    }
}
