using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class EnforceOnePortfolioPerFund : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_portfolios_fund_id",
                schema: "trading",
                table: "portfolios");

            migrationBuilder.CreateIndex(
                name: "ux_portfolios_fund_id",
                schema: "trading",
                table: "portfolios",
                column: "fund_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_portfolios_fund_id",
                schema: "trading",
                table: "portfolios");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_fund_id",
                schema: "trading",
                table: "portfolios",
                column: "fund_id");
        }
    }
}
