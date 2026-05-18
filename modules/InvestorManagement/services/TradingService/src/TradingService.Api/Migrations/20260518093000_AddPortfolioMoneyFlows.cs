using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPortfolioMoneyFlows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "portfolio_money_flows",
                schema: "trading",
                columns: table => new
                {
                    entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fund_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entry_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    direction = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    source = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    reason = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    source_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_system_generated = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_portfolio_money_flows", x => x.entry_id);
                    table.ForeignKey(
                        name: "FK_portfolio_money_flows_executions_source_execution_id",
                        column: x => x.source_execution_id,
                        principalSchema: "trading",
                        principalTable: "executions",
                        principalColumn: "execution_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_portfolio_money_flows_orders_source_order_id",
                        column: x => x.source_order_id,
                        principalSchema: "trading",
                        principalTable: "orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_portfolio_money_flows_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_money_flows_portfolio_time",
                schema: "trading",
                table: "portfolio_money_flows",
                columns: new[] { "portfolio_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ux_portfolio_money_flows_source_execution",
                schema: "trading",
                table: "portfolio_money_flows",
                column: "source_execution_id",
                unique: true,
                filter: "source_execution_id is not null");

            migrationBuilder.CreateIndex(
                name: "IX_portfolio_money_flows_source_order_id",
                schema: "trading",
                table: "portfolio_money_flows",
                column: "source_order_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "portfolio_money_flows",
                schema: "trading");
        }
    }
}
