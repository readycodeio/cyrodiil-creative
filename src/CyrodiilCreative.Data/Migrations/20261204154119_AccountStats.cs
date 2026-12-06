using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountStats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "first_seen",
                table: "accounts",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<int>(
                name: "joins",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "pieces_placed",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "pieces_removed",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "seconds_played",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "visits",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // Until now an account had a row only once its game had said a nickname. Every owner of an island gets one,
            // so the table holds every account the server knows, and an account was first seen as its island was made,
            // or, with no island, when it was last seen. The times are copied as the store wrote them.
            migrationBuilder.Sql("""
                INSERT INTO accounts (account, nickname, first_seen, last_seen, joins, seconds_played, pieces_placed, pieces_removed, visits)
                SELECT owner, '', created_at, created_at, 0, 0, 0, 0, 0 FROM islands WHERE owner NOT IN (SELECT account FROM accounts)
                """);
            migrationBuilder.Sql("""
                UPDATE accounts SET first_seen = COALESCE((SELECT created_at FROM islands WHERE islands.owner = accounts.account), last_seen)
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "first_seen",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "joins",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "pieces_placed",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "pieces_removed",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "seconds_played",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "visits",
                table: "accounts");
        }
    }
}
