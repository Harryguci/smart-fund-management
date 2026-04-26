using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class SyncTradingModelPhase4AndRebalancing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "commission_amount",
                schema: "trading",
                table: "orders",
                type: "numeric(19,6)",
                precision: 19,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "commission_currency",
                schema: "trading",
                table: "orders",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "original_order_type",
                schema: "trading",
                table: "orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "parent_order_id",
                schema: "trading",
                table: "orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "settlement_date",
                schema: "trading",
                table: "orders",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "stop_price",
                schema: "trading",
                table: "orders",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "stop_triggered",
                schema: "trading",
                table: "orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "stop_triggered_at",
                schema: "trading",
                table: "orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "time_in_force",
                schema: "trading",
                table: "orders",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "trailing_stop_percent",
                schema: "trading",
                table: "orders",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "triggered_by_stop_order_id",
                schema: "trading",
                table: "orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "order_amendments",
                schema: "trading",
                columns: table => new
                {
                    amendment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amendment_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    old_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    new_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    old_limit_price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    new_limit_price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    old_stop_price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    new_stop_price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    old_time_in_force = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    new_time_in_force = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    old_trailing_stop_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    new_trailing_stop_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    changed_by = table.Column<string>(type: "text", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_amendments", x => x.amendment_id);
                    table.ForeignKey(
                        name: "FK_order_amendments_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "trading",
                        principalTable: "orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "order_commissions",
                schema: "trading",
                columns: table => new
                {
                    commission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    commission_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_commissions", x => x.commission_id);
                    table.ForeignKey(
                        name: "FK_order_commissions_executions_execution_id",
                        column: x => x.execution_id,
                        principalSchema: "trading",
                        principalTable: "executions",
                        principalColumn: "execution_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_order_commissions_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "trading",
                        principalTable: "orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "rebalance_runs",
                schema: "trading",
                columns: table => new
                {
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allocation_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    trigger_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    total_deviation_before = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    total_deviation_after = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    total_portfolio_value = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    total_orders = table.Column<int>(type: "integer", nullable: false),
                    buy_orders = table.Column<int>(type: "integer", nullable: false),
                    sell_orders = table.Column<int>(type: "integer", nullable: false),
                    estimated_turnover = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    estimated_cost = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: true),
                    tolerance_threshold = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    is_within_tolerance = table.Column<bool>(type: "boolean", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_by = table.Column<string>(type: "text", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    executed_by = table.Column<string>(type: "text", nullable: true),
                    executed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_by = table.Column<string>(type: "text", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancel_reason = table.Column<string>(type: "text", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rebalance_runs", x => x.run_id);
                    table.ForeignKey(
                        name: "FK_rebalance_runs_allocation_plans_allocation_plan_id",
                        column: x => x.allocation_plan_id,
                        principalSchema: "trading",
                        principalTable: "allocation_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rebalance_runs_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rebalance_schedules",
                schema: "trading",
                columns: table => new
                {
                    schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allocation_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    cron_expression = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    last_run_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_run_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    next_run_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    total_runs = table.Column<int>(type: "integer", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rebalance_schedules", x => x.schedule_id);
                    table.ForeignKey(
                        name: "FK_rebalance_schedules_allocation_plans_allocation_plan_id",
                        column: x => x.allocation_plan_id,
                        principalSchema: "trading",
                        principalTable: "allocation_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rebalance_schedules_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rebalance_thresholds",
                schema: "trading",
                columns: table => new
                {
                    threshold_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allocation_target_id = table.Column<Guid>(type: "uuid", nullable: true),
                    drift_threshold = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    min_trigger_days = table.Column<int>(type: "integer", nullable: true),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    last_triggered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rebalance_thresholds", x => x.threshold_id);
                    table.ForeignKey(
                        name: "FK_rebalance_thresholds_allocation_targets_allocation_target_id",
                        column: x => x.allocation_target_id,
                        principalSchema: "trading",
                        principalTable: "allocation_targets",
                        principalColumn: "target_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_rebalance_thresholds_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "settlement_batches",
                schema: "trading",
                columns: table => new
                {
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    settlement_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    total_settlement_amount = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    total_items = table.Column<int>(type: "integer", nullable: false),
                    settled_items = table.Column<int>(type: "integer", nullable: false),
                    failed_items = table.Column<int>(type: "integer", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    settled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    processed_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_batches", x => x.batch_id);
                });

            migrationBuilder.CreateTable(
                name: "rebalance_orders",
                schema: "trading",
                columns: table => new
                {
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_id = table.Column<Guid>(type: "uuid", nullable: true),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    symbol = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    current_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    target_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    deviation = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    current_value = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    target_value = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    estimated_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    estimated_price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    estimated_value = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    priority = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    is_selected = table.Column<bool>(type: "boolean", nullable: false),
                    is_executed = table.Column<bool>(type: "boolean", nullable: false),
                    executed_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rebalance_orders", x => x.order_id);
                    table.ForeignKey(
                        name: "FK_rebalance_orders_rebalance_runs_run_id",
                        column: x => x.run_id,
                        principalSchema: "trading",
                        principalTable: "rebalance_runs",
                        principalColumn: "run_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "settlement_batch_items",
                schema: "trading",
                columns: table => new
                {
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    settlement_amount = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    direction = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    failure_reason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    settled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_batch_items", x => x.item_id);
                    table.ForeignKey(
                        name: "FK_settlement_batch_items_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "trading",
                        principalTable: "orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_settlement_batch_items_settlement_batches_batch_id",
                        column: x => x.batch_id,
                        principalSchema: "trading",
                        principalTable: "settlement_batches",
                        principalColumn: "batch_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_orders_parent_order_id",
                schema: "trading",
                table: "orders",
                column: "parent_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_amendments_order_id",
                schema: "trading",
                table: "order_amendments",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_amendments_order_time",
                schema: "trading",
                table: "order_amendments",
                columns: new[] { "order_id", "changed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_order_commissions_execution_id",
                schema: "trading",
                table: "order_commissions",
                column: "execution_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_commissions_order_id",
                schema: "trading",
                table: "order_commissions",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_orders_run",
                schema: "trading",
                table: "rebalance_orders",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_orders_run_action",
                schema: "trading",
                table: "rebalance_orders",
                columns: new[] { "run_id", "action" });

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_orders_symbol",
                schema: "trading",
                table: "rebalance_orders",
                column: "symbol");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_runs_allocation_plan",
                schema: "trading",
                table: "rebalance_runs",
                column: "allocation_plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_runs_created_at",
                schema: "trading",
                table: "rebalance_runs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_runs_portfolio",
                schema: "trading",
                table: "rebalance_runs",
                column: "portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_runs_portfolio_status",
                schema: "trading",
                table: "rebalance_runs",
                columns: new[] { "portfolio_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_runs_status",
                schema: "trading",
                table: "rebalance_runs",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_runs_trigger_type",
                schema: "trading",
                table: "rebalance_runs",
                column: "trigger_type");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_schedules_allocation_plan",
                schema: "trading",
                table: "rebalance_schedules",
                column: "allocation_plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_schedules_enabled",
                schema: "trading",
                table: "rebalance_schedules",
                column: "is_enabled");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_schedules_next_run",
                schema: "trading",
                table: "rebalance_schedules",
                column: "next_run_at");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_schedules_portfolio",
                schema: "trading",
                table: "rebalance_schedules",
                column: "portfolio_id");

            migrationBuilder.CreateIndex(
                name: "IX_rebalance_thresholds_allocation_target_id",
                schema: "trading",
                table: "rebalance_thresholds",
                column: "allocation_target_id");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_thresholds_enabled",
                schema: "trading",
                table: "rebalance_thresholds",
                column: "is_enabled");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_thresholds_portfolio",
                schema: "trading",
                table: "rebalance_thresholds",
                column: "portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_rebalance_thresholds_portfolio_target",
                schema: "trading",
                table: "rebalance_thresholds",
                columns: new[] { "portfolio_id", "allocation_target_id" });

            migrationBuilder.CreateIndex(
                name: "ix_settlement_batch_items_batch_id",
                schema: "trading",
                table: "settlement_batch_items",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "ix_settlement_batch_items_batch_status",
                schema: "trading",
                table: "settlement_batch_items",
                columns: new[] { "batch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_settlement_batch_items_order_id",
                schema: "trading",
                table: "settlement_batch_items",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_settlement_batch_items_status",
                schema: "trading",
                table: "settlement_batch_items",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_settlement_batches_date",
                schema: "trading",
                table: "settlement_batches",
                column: "settlement_date");

            migrationBuilder.CreateIndex(
                name: "ix_settlement_batches_date_status",
                schema: "trading",
                table: "settlement_batches",
                columns: new[] { "settlement_date", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_settlement_batches_status",
                schema: "trading",
                table: "settlement_batches",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_amendments",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "order_commissions",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "rebalance_orders",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "rebalance_schedules",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "rebalance_thresholds",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "settlement_batch_items",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "rebalance_runs",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "settlement_batches",
                schema: "trading");

            migrationBuilder.DropIndex(
                name: "ix_orders_parent_order_id",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "commission_amount",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "commission_currency",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "original_order_type",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "parent_order_id",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "settlement_date",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "stop_price",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "stop_triggered",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "stop_triggered_at",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "time_in_force",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "trailing_stop_percent",
                schema: "trading",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "triggered_by_stop_order_id",
                schema: "trading",
                table: "orders");
        }
    }
}
