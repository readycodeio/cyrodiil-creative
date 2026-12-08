using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class IslandCleared : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "island_cleared",
                columns: table => new
                {
                    island_id = table.Column<long>(type: "INTEGER", nullable: false),
                    location = table.Column<string>(type: "TEXT", nullable: false),
                    ref_id = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_island_cleared", x => new { x.island_id, x.location, x.ref_id });
                    table.ForeignKey(
                        name: "FK_island_cleared_islands_island_id",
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
                name: "island_cleared");
        }
    }
}
