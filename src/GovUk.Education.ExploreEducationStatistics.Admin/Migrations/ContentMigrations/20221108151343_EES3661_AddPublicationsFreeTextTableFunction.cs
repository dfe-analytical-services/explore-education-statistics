using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GovUk.Education.ExploreEducationStatistics.Admin.Migrations.ContentMigrations;

[ExcludeFromCodeCoverage]
// ReSharper disable once InconsistentNaming
public partial class EES3661_AddPublicationsFreeTextTableFunction : Migration
{
    internal const string MigrationId = "20221108151343";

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
            IF OBJECT_ID(N'dbo.PublicationsFreeTextTable') IS NOT NULL
            BEGIN
                REVOKE SELECT ON dbo.PublicationsFreeTextTable TO [content];
                DROP FUNCTION dbo.PublicationsFreeTextTable;
            END
            """
        );
    }
}
