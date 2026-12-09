using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fawkes.Store.Migrations
{
    /// <inheritdoc />
    public partial class AddOverviewLayout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OverviewLayout",
                schema: "Core",
                table: "Devices",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OverviewLayout",
                schema: "Core",
                table: "Devices");
        }
    }
}
