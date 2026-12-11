using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RustAdminPanel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMarkerOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Owner",
                table: "MapMarkers",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Owner",
                table: "MapMarkers");
        }
    }
}
