using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class SyncTradingModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "executed_value",
                schema: "trading",
                table: "liquidation_plans",
                type: "numeric(19,4)",
                precision: 19,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_target_value",
                schema: "trading",
                table: "liquidation_plans",
                type: "numeric(19,4)",
                precision: 19,
                scale: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "bulk_order_batches",
                schema: "trading",
                columns: table => new
                {
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    total_orders = table.Column<int>(type: "integer", nullable: false),
                    created_orders = table.Column<int>(type: "integer", nullable: false),
                    failed_orders = table.Column<int>(type: "integer", nullable: false),
                    total_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    estimated_proceeds = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bulk_order_batches", x => x.batch_id);
                    table.ForeignKey(
                        name: "FK_bulk_order_batches_liquidation_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "trading",
                        principalTable: "liquidation_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_bulk_order_batches_plan",
                schema: "trading",
                table: "bulk_order_batches",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_bulk_order_batches_plan_status",
                schema: "trading",
                table: "bulk_order_batches",
                columns: new[] { "plan_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_bulk_order_batches_status",
                schema: "trading",
                table: "bulk_order_batches",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bulk_order_batches",
                schema: "trading");

            migrationBuilder.DropColumn(
                name: "executed_value",
                schema: "trading",
                table: "liquidation_plans");

            migrationBuilder.DropColumn(
                name: "total_target_value",
                schema: "trading",
                table: "liquidation_plans");
        }
    }
}
