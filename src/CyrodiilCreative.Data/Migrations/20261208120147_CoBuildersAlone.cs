using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class CoBuildersAlone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Co-builders build while the owner is away unless the owner turns it off: so on every island there is.
            migrationBuilder.AddColumn<bool>(
                name: "co_builders_alone",
                table: "islands",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "co_builders_alone",
                table: "islands");
        }
    }
}
