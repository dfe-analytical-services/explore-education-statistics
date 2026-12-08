using System.Diagnostics.CodeAnalysis;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using Microsoft.EntityFrameworkCore.Migrations;
using static GovUk.Education.ExploreEducationStatistics.Admin.Migrations.MigrationConstants;

#nullable disable

namespace GovUk.Education.ExploreEducationStatistics.Admin.Migrations.ContentMigrations;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
public partial class Ees7966DropFunctionReleaseFilesFreeTextTable : Migration
{
    private const string PreviousReleaseFilesFullTextSearchMigrationId =
        EES4669_AddReleaseFilesFullTextSearch.MigrationId;

    private const string PreviousReleaseFilesFullTextSearchMigrationName = nameof(
        EES4669_AddReleaseFilesFullTextSearch
    );

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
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

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.SqlFromFile(
            ContentMigrationsPath,
            $"{PreviousReleaseFilesFullTextSearchMigrationId}_{PreviousReleaseFilesFullTextSearchMigrationName}_FullTextIndex.sql",
            suppressTransaction: true
        );
        migrationBuilder.SqlFromFile(
            ContentMigrationsPath,
            $"{PreviousReleaseFilesFullTextSearchMigrationId}_{PreviousReleaseFilesFullTextSearchMigrationName}_Routine_ReleaseFilesFreeTextTable.sql"
        );
        migrationBuilder.Sql("GRANT SELECT ON dbo.ReleaseFilesFreeTextTable TO [content]");
    }
}
