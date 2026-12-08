using System.Diagnostics.CodeAnalysis;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using Microsoft.EntityFrameworkCore.Migrations;
using static GovUk.Education.ExploreEducationStatistics.Admin.Migrations.MigrationConstants;

#nullable disable

namespace GovUk.Education.ExploreEducationStatistics.Admin.Migrations.ContentMigrations;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
public partial class Ees6063DropFunctionPublicationsFreeTextTable : Migration
{
    private const string PreviousPublicationsFreeTextTableMigrationId =
        EES3661_AddPublicationsFreeTextTableFunction.MigrationId;

    private const string PreviousPublicationsFullTextCatalogAndIndexMigrationId =
        EES3661_AddPublicationsFullTextCatalogAndIndex.MigrationId;

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF OBJECT_ID(N'dbo.PublicationsFreeTextTable') IS NOT NULL
            BEGIN
                REVOKE SELECT ON dbo.PublicationsFreeTextTable TO [content];
                DROP FUNCTION dbo.PublicationsFreeTextTable;
            END
            """
        );
        migrationBuilder.Sql(
            """
            IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.Publications'))
                DROP FULLTEXT INDEX ON dbo.Publications;
            """,
            suppressTransaction: true
        );
        migrationBuilder.Sql(
            """
            IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'PublicationsFullTextCatalog')
                DROP FULLTEXT CATALOG PublicationsFullTextCatalog;
            """,
            suppressTransaction: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.SqlFromFile(
            ContentMigrationsPath,
            $"{PreviousPublicationsFullTextCatalogAndIndexMigrationId}_PublicationsFullTextCatalogAndIndex.sql",
            suppressTransaction: true
        );
        migrationBuilder.SqlFromFile(
            ContentMigrationsPath,
            $"{PreviousPublicationsFreeTextTableMigrationId}_Routine_PublicationsFreeTextTable.sql"
        );
        migrationBuilder.Sql("GRANT SELECT ON dbo.PublicationsFreeTextTable TO [content]");
    }
}
