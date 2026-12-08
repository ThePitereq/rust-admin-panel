using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RustAdminPanel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusAndWipes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StatusSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WipeId = table.Column<long>(type: "bigint", nullable: false),
                    CapturedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OnlineCount = table.Column<int>(type: "integer", nullable: false),
                    SleeperCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatusSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Wipes",
                columns: table => new
                {
                    WipeId = table.Column<long>(type: "bigint", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MapSize = table.Column<int>(type: "integer", nullable: false),
                    MapSeed = table.Column<long>(type: "bigint", nullable: false),
                    MapUrl = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Wipes", x => x.WipeId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StatusSnapshots_CapturedAt",
                table: "StatusSnapshots",
                column: "CapturedAt");

            migrationBuilder.CreateIndex(
                name: "IX_StatusSnapshots_WipeId_CapturedAt",
                table: "StatusSnapshots",
                columns: new[] { "WipeId", "CapturedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StatusSnapshots");

            migrationBuilder.DropTable(
                name: "Wipes");
        }
    }
}
