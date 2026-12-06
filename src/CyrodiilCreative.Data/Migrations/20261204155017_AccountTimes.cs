using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountTimes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The time connected is told apart from here on: on the account's own island, or on the islands of others.
            // What was counted before, in the hour this column was there, was counted as one, and stays as time at home.
            migrationBuilder.RenameColumn(
                name: "seconds_played",
                table: "accounts",
                newName: "seconds_at_home");

            migrationBuilder.AddColumn<long>(
                name: "seconds_away",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "seconds_away",
                table: "accounts");

            migrationBuilder.RenameColumn(
                name: "seconds_at_home",
                table: "accounts",
                newName: "seconds_played");
        }
    }
}
