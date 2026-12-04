using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class IslandBackups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "island_backups",
                columns: table => new
                {
                    island_id = table.Column<long>(type: "INTEGER", nullable: false),
                    slot = table.Column<int>(type: "INTEGER", nullable: false),
                    note = table.Column<string>(type: "TEXT", nullable: false),
                    weather = table.Column<string>(type: "TEXT", nullable: false),
                    saved_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_island_backups", x => new { x.island_id, x.slot });
                    table.ForeignKey(
                        name: "FK_island_backups_islands_island_id",
                        column: x => x.island_id,
                        principalTable: "islands",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "island_backup_pieces",
                columns: table => new
                {
                    island_id = table.Column<long>(type: "INTEGER", nullable: false),
                    slot = table.Column<int>(type: "INTEGER", nullable: false),
                    id = table.Column<long>(type: "INTEGER", nullable: false),
                    key = table.Column<string>(type: "TEXT", nullable: false),
                    x = table.Column<float>(type: "REAL", nullable: false),
                    y = table.Column<float>(type: "REAL", nullable: false),
                    z = table.Column<float>(type: "REAL", nullable: false),
                    pitch = table.Column<float>(type: "REAL", nullable: false),
                    yaw = table.Column<float>(type: "REAL", nullable: false),
                    roll = table.Column<float>(type: "REAL", nullable: false),
                    scale = table.Column<float>(type: "REAL", nullable: false),
                    collides = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_island_backup_pieces", x => new { x.island_id, x.slot, x.id });
                    table.ForeignKey(
                        name: "FK_island_backup_pieces_island_backups_island_id_slot",
                        columns: x => new { x.island_id, x.slot },
                        principalTable: "island_backups",
                        principalColumns: new[] { "island_id", "slot" },
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "island_backup_pieces");

            migrationBuilder.DropTable(
                name: "island_backups");
        }
    }
}
