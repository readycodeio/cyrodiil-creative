using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class IslandAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "access",
                table: "islands",
                type: "TEXT",
                nullable: false,
                defaultValue: "private");

            migrationBuilder.AddColumn<float>(
                name: "arrival_x",
                table: "islands",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<float>(
                name: "arrival_y",
                table: "islands",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<float>(
                name: "arrival_yaw",
                table: "islands",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<float>(
                name: "arrival_z",
                table: "islands",
                type: "REAL",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    account = table.Column<string>(type: "TEXT", nullable: false),
                    nickname = table.Column<string>(type: "TEXT", nullable: false),
                    last_seen = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounts", x => x.account);
                });

            migrationBuilder.CreateTable(
                name: "island_bars",
                columns: table => new
                {
                    island_id = table.Column<long>(type: "INTEGER", nullable: false),
                    account = table.Column<string>(type: "TEXT", nullable: false),
                    nickname = table.Column<string>(type: "TEXT", nullable: false),
                    barred_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_island_bars", x => new { x.island_id, x.account });
                    table.ForeignKey(
                        name: "FK_island_bars_islands_island_id",
                        column: x => x.island_id,
                        principalTable: "islands",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accounts");

            migrationBuilder.DropTable(
                name: "island_bars");

            migrationBuilder.DropColumn(
                name: "access",
                table: "islands");

            migrationBuilder.DropColumn(
                name: "arrival_x",
                table: "islands");

            migrationBuilder.DropColumn(
                name: "arrival_y",
                table: "islands");

            migrationBuilder.DropColumn(
                name: "arrival_yaw",
                table: "islands");

            migrationBuilder.DropColumn(
                name: "arrival_z",
                table: "islands");
        }
    }
}
