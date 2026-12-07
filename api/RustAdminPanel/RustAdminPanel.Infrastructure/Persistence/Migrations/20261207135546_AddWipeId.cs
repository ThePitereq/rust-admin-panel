using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RustAdminPanel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWipeId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "WipeId",
                table: "PlayerEvents",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "WipeId",
                table: "InventorySnapshots",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerEvents_WipeId_OccurredAt",
                table: "PlayerEvents",
                columns: new[] { "WipeId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_InventorySnapshots_PlayerId_WipeId_CapturedAt",
                table: "InventorySnapshots",
                columns: new[] { "PlayerId", "WipeId", "CapturedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PlayerEvents_WipeId_OccurredAt",
                table: "PlayerEvents");

            migrationBuilder.DropIndex(
                name: "IX_InventorySnapshots_PlayerId_WipeId_CapturedAt",
                table: "InventorySnapshots");

            migrationBuilder.DropColumn(
                name: "WipeId",
                table: "PlayerEvents");

            migrationBuilder.DropColumn(
                name: "WipeId",
                table: "InventorySnapshots");
        }
    }
}
