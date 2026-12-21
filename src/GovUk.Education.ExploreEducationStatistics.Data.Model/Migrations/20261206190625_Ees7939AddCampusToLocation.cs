using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GovUk.Education.ExploreEducationStatistics.Data.Model.Migrations
{
    /// <inheritdoc />
    public partial class Ees7939AddCampusToLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Campus_Code",
                table: "Location",
                type: "nvarchar(450)",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Campus_Name",
                table: "Location",
                type: "nvarchar(max)",
                nullable: true
            );

            migrationBuilder.CreateIndex(name: "IX_Location_Campus_Code", table: "Location", column: "Campus_Code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) { }
    }
}
