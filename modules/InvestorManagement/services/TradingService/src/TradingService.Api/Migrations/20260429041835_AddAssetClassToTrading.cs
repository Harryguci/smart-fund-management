using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetClassToTrading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "asset_class",
                schema: "trading",
                table: "positions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Stock");

            migrationBuilder.AddColumn<string>(
                name: "asset_class",
                schema: "trading",
                table: "orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Stock");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "asset_class",
                schema: "trading",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "asset_class",
                schema: "trading",
                table: "orders");
        }
    }
}
