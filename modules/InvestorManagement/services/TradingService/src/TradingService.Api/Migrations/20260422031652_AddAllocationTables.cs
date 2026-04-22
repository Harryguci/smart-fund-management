using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAllocationTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "allocation_plans",
                schema: "trading",
                columns: table => new
                {
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    target_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    current_deviation = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    total_target_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allocation_plans", x => x.plan_id);
                    table.ForeignKey(
                        name: "FK_allocation_plans_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "allocation_analyses",
                schema: "trading",
                columns: table => new
                {
                    analysis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analysis_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    total_portfolio_value = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    total_deviation = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    is_within_tolerance = table.Column<bool>(type: "boolean", nullable: false),
                    tolerance_threshold = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    recommendations_json = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allocation_analyses", x => x.analysis_id);
                    table.ForeignKey(
                        name: "FK_allocation_analyses_allocation_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "trading",
                        principalTable: "allocation_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "allocation_targets",
                schema: "trading",
                columns: table => new
                {
                    target_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    symbol = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    target_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    min_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    max_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    current_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    deviation = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allocation_targets", x => x.target_id);
                    table.ForeignKey(
                        name: "FK_allocation_targets_allocation_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "trading",
                        principalTable: "allocation_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_allocation_analyses_date",
                schema: "trading",
                table: "allocation_analyses",
                column: "analysis_date");

            migrationBuilder.CreateIndex(
                name: "ix_allocation_analyses_plan",
                schema: "trading",
                table: "allocation_analyses",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_allocation_plans_portfolio",
                schema: "trading",
                table: "allocation_plans",
                column: "portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_allocation_plans_portfolio_status",
                schema: "trading",
                table: "allocation_plans",
                columns: new[] { "portfolio_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_allocation_plans_status",
                schema: "trading",
                table: "allocation_plans",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_allocation_targets_category",
                schema: "trading",
                table: "allocation_targets",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "ix_allocation_targets_plan",
                schema: "trading",
                table: "allocation_targets",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_allocation_targets_plan_category",
                schema: "trading",
                table: "allocation_targets",
                columns: new[] { "plan_id", "category" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "allocation_analyses",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "allocation_targets",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "allocation_plans",
                schema: "trading");
        }
    }
}
