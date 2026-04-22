using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLiquidationTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "liquidation_plans",
                schema: "trading",
                columns: table => new
                {
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    liquidation_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    target_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    target_amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: true),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    target_completion_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tax_lot_strategy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    allow_partial_execution = table.Column<bool>(type: "boolean", nullable: false),
                    compliance_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    compliance_notes = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    submitted_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approved_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    executed_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    executed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancel_reason = table.Column<string>(type: "text", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_liquidation_plans", x => x.plan_id);
                    table.ForeignKey(
                        name: "FK_liquidation_plans_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tax_lots",
                schema: "trading",
                columns: table => new
                {
                    lot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    symbol = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    cost_basis = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    cost_per_unit = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    purchase_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    settlement_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    source_execution_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    available_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    reserved_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_lots", x => x.lot_id);
                    table.ForeignKey(
                        name: "FK_tax_lots_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "liquidation_tasks",
                schema: "trading",
                columns: table => new
                {
                    task_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    symbol = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    target_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    executed_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    target_price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    order_batch_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    generated_order_count = table.Column<int>(type: "integer", nullable: false),
                    completed_order_count = table.Column<int>(type: "integer", nullable: false),
                    average_execution_price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    retry_count = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_liquidation_tasks", x => x.task_id);
                    table.ForeignKey(
                        name: "FK_liquidation_tasks_liquidation_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "trading",
                        principalTable: "liquidation_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tax_lot_assignments",
                schema: "trading",
                columns: table => new
                {
                    assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: true),
                    order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    assigned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    assigned_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_released = table.Column<bool>(type: "boolean", nullable: false),
                    released_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    release_reason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_lot_assignments", x => x.assignment_id);
                    table.ForeignKey(
                        name: "FK_tax_lot_assignments_liquidation_tasks_task_id",
                        column: x => x.task_id,
                        principalSchema: "trading",
                        principalTable: "liquidation_tasks",
                        principalColumn: "task_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_tax_lot_assignments_tax_lots_lot_id",
                        column: x => x.lot_id,
                        principalSchema: "trading",
                        principalTable: "tax_lots",
                        principalColumn: "lot_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_plans_created",
                schema: "trading",
                table: "liquidation_plans",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_plans_portfolio",
                schema: "trading",
                table: "liquidation_plans",
                column: "portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_plans_portfolio_status",
                schema: "trading",
                table: "liquidation_plans",
                columns: new[] { "portfolio_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_plans_status",
                schema: "trading",
                table: "liquidation_plans",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_plans_type",
                schema: "trading",
                table: "liquidation_plans",
                column: "liquidation_type");

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_tasks_plan",
                schema: "trading",
                table: "liquidation_tasks",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_tasks_plan_status",
                schema: "trading",
                table: "liquidation_tasks",
                columns: new[] { "plan_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_tasks_status",
                schema: "trading",
                table: "liquidation_tasks",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_liquidation_tasks_symbol",
                schema: "trading",
                table: "liquidation_tasks",
                column: "symbol");

            migrationBuilder.CreateIndex(
                name: "ix_tax_lot_assignments_lot",
                schema: "trading",
                table: "tax_lot_assignments",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_tax_lot_assignments_order",
                schema: "trading",
                table: "tax_lot_assignments",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_tax_lot_assignments_released",
                schema: "trading",
                table: "tax_lot_assignments",
                column: "is_released");

            migrationBuilder.CreateIndex(
                name: "ix_tax_lot_assignments_task",
                schema: "trading",
                table: "tax_lot_assignments",
                column: "task_id");

            migrationBuilder.CreateIndex(
                name: "ix_tax_lots_active",
                schema: "trading",
                table: "tax_lots",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_tax_lots_portfolio",
                schema: "trading",
                table: "tax_lots",
                column: "portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_tax_lots_portfolio_symbol_active",
                schema: "trading",
                table: "tax_lots",
                columns: new[] { "portfolio_id", "symbol", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_tax_lots_symbol",
                schema: "trading",
                table: "tax_lots",
                column: "symbol");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tax_lot_assignments",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "liquidation_tasks",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "tax_lots",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "liquidation_plans",
                schema: "trading");
        }
    }
}
