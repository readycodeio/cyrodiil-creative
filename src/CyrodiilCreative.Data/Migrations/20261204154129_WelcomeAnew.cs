using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyrodiilCreative.Data.Migrations
{
    /// <inheritdoc />
    public partial class WelcomeAnew : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The welcome became a guide of four pages to what the mode is, and every account is to see it once,
            // one that has built already too: the mark that it was seen goes for everyone. The checklist's and the
            // precise tool's stay.
            migrationBuilder.Sql("DELETE FROM account_guides WHERE guide = 'welcome'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Who had seen the welcome before is not kept: nothing to put back.
        }
    }
}
