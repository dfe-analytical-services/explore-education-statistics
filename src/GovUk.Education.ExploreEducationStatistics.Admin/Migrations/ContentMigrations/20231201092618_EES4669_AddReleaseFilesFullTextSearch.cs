using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GovUk.Education.ExploreEducationStatistics.Admin.Migrations.ContentMigrations;

[ExcludeFromCodeCoverage]
// ReSharper disable once InconsistentNaming
public partial class EES4669_AddReleaseFilesFullTextSearch : Migration
{
    internal const string MigrationId = "20231201092618";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Intentionally a no-op migration.
        //
        // Full-text search via the database was removed in EES-6063 and EES-7966, whose migrations drop anything
        // this migration created.
        //
        // EES-7966 also removed the SQL Server full-text search component from the database container used for
        // local development. Skipping this migration means an empty database can be set up on a SQL Server
        // instance that doesn't have the full-text search component installed.
        //
        // See the git history of this file for the original migration.
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF OBJECT_ID(N'dbo.ReleaseFilesFreeTextTable') IS NOT NULL
            BEGIN
                REVOKE SELECT ON dbo.ReleaseFilesFreeTextTable TO [content];
                DROP FUNCTION dbo.ReleaseFilesFreeTextTable;
            END
            """
        );
        migrationBuilder.Sql(
            """
            IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.ReleaseFiles'))
                DROP FULLTEXT INDEX ON dbo.ReleaseFiles;
            """,
            suppressTransaction: true
        );
        migrationBuilder.Sql(
            """
            IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'ReleaseFilesFullTextCatalog')
                DROP FULLTEXT CATALOG ReleaseFilesFullTextCatalog;
            """,
            suppressTransaction: true
        );
    }
}
