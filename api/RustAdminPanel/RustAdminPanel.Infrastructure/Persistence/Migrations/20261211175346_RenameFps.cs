using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RustAdminPanel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameFps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ServerFps",
                table: "StatusSnapshots",
                newName: "Fps");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Fps",
                table: "StatusSnapshots",
                newName: "ServerFps");
        }
    }
}
