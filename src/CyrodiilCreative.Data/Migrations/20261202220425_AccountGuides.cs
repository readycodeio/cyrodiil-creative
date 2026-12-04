using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountGuides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "account_guides",
                columns: table => new
                {
                    account = table.Column<string>(type: "TEXT", nullable: false),
                    guide = table.Column<string>(type: "TEXT", nullable: false),
                    seen_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_guides", x => new { x.account, x.guide });
                });

            // An owner who has built already knows the mode: their account never sees the welcome or the checklist. The
            // time is written as the store writes one (EF Core's text of a DateTimeOffset).
            migrationBuilder.Sql("""
                INSERT INTO account_guides (account, guide, seen_at)
                SELECT owner, 'welcome', strftime('%Y-%m-%d %H:%M:%S', 'now') || '+00:00' FROM islands WHERE piece_count > 0
                UNION ALL
                SELECT owner, 'checklist', strftime('%Y-%m-%d %H:%M:%S', 'now') || '+00:00' FROM islands WHERE piece_count > 0
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_guides");
        }
    }
}
