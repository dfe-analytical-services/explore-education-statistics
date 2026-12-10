using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GovUk.Education.ExploreEducationStatistics.Admin.Migrations.ContentMigrations
{
    /// <inheritdoc />
    public partial class Egsd67AddTenantToThemesAndGlossaryEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Tenant",
                table: "Themes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ees"
            );

            migrationBuilder.AddColumn<string>(
                name: "Tenant",
                table: "GlossaryEntries",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ees"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Tenant", table: "Themes");

            migrationBuilder.DropColumn(name: "Tenant", table: "GlossaryEntries");
        }
    }
}
