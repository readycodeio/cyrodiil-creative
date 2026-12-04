using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class SavedGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "saved_groups",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    account = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    piece_count = table.Column<int>(type: "INTEGER", nullable: false),
                    size_x = table.Column<float>(type: "REAL", nullable: false),
                    size_y = table.Column<float>(type: "REAL", nullable: false),
                    size_z = table.Column<float>(type: "REAL", nullable: false),
                    cover_key = table.Column<string>(type: "TEXT", nullable: false),
                    saved_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_saved_groups", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "saved_group_pieces",
                columns: table => new
                {
                    group_id = table.Column<long>(type: "INTEGER", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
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
                    table.PrimaryKey("PK_saved_group_pieces", x => new { x.group_id, x.position });
                    table.ForeignKey(
                        name: "FK_saved_group_pieces_saved_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "saved_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_saved_groups_account",
                table: "saved_groups",
                column: "account");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "saved_group_pieces");

            migrationBuilder.DropTable(
                name: "saved_groups");
        }
    }
}
