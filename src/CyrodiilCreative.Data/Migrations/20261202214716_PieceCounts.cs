using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class PieceCounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "piece_count",
                table: "islands",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // The islands kept before the count was are counted once, here; the store keeps it from then.
            migrationBuilder.Sql("UPDATE islands SET piece_count = (SELECT COUNT(*) FROM pieces WHERE pieces.island_id = islands.id)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "piece_count",
                table: "islands");
        }
    }
}
