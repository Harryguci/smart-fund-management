using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCertificateTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "fund_certificate_types",
                schema: "trading",
                columns: table => new
                {
                    type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fund_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    certificate_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    certificate_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    unit_nav = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fund_certificate_types", x => x.type_id);
                });

            migrationBuilder.CreateTable(
                name: "fund_certificate_balances",
                schema: "trading",
                columns: table => new
                {
                    balance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    portfolio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    certificate_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    available_quantity = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    pending_in_quantity = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    pending_out_quantity = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    last_valuation_date = table.Column<DateOnly>(type: "date", nullable: true),
                    last_valuation_price = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fund_certificate_balances", x => x.balance_id);
                    table.ForeignKey(
                        name: "FK_fund_certificate_balances_fund_certificate_types_certificat~",
                        column: x => x.certificate_type_id,
                        principalSchema: "trading",
                        principalTable: "fund_certificate_types",
                        principalColumn: "type_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fund_certificate_balances_portfolios_portfolio_id",
                        column: x => x.portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fund_certificate_transfers",
                schema: "trading",
                columns: table => new
                {
                    transfer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transfer_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    certificate_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_portfolio_id = table.Column<Guid>(type: "uuid", nullable: true),
                    target_portfolio_id = table.Column<Guid>(type: "uuid", nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    total_amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: true),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    transfer_date = table.Column<DateOnly>(type: "date", nullable: false),
                    settlement_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reference_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    submitted_by = table.Column<string>(type: "text", nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approved_by = table.Column<string>(type: "text", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    settled_by = table.Column<string>(type: "text", nullable: true),
                    settled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_by = table.Column<string>(type: "text", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancel_reason = table.Column<string>(type: "text", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fund_certificate_transfers", x => x.transfer_id);
                    table.ForeignKey(
                        name: "FK_fund_certificate_transfers_fund_certificate_types_certifica~",
                        column: x => x.certificate_type_id,
                        principalSchema: "trading",
                        principalTable: "fund_certificate_types",
                        principalColumn: "type_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fund_certificate_transfers_portfolios_source_portfolio_id",
                        column: x => x.source_portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fund_certificate_transfers_portfolios_target_portfolio_id",
                        column: x => x.target_portfolio_id,
                        principalSchema: "trading",
                        principalTable: "portfolios",
                        principalColumn: "portfolio_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fund_certificate_transfer_history",
                schema: "trading",
                columns: table => new
                {
                    history_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transfer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    changed_by = table.Column<string>(type: "text", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    metadata = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fund_certificate_transfer_history", x => x.history_id);
                    table.ForeignKey(
                        name: "FK_fund_certificate_transfer_history_fund_certificate_transfer~",
                        column: x => x.transfer_id,
                        principalSchema: "trading",
                        principalTable: "fund_certificate_transfers",
                        principalColumn: "transfer_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_balances_certificate",
                schema: "trading",
                table: "fund_certificate_balances",
                column: "certificate_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_balances_portfolio",
                schema: "trading",
                table: "fund_certificate_balances",
                column: "portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_balances_portfolio_certificate",
                schema: "trading",
                table: "fund_certificate_balances",
                columns: new[] { "portfolio_id", "certificate_type_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_transfer_history_transfer_time",
                schema: "trading",
                table: "fund_certificate_transfer_history",
                columns: new[] { "transfer_id", "changed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_transfers_certificate_status",
                schema: "trading",
                table: "fund_certificate_transfers",
                columns: new[] { "certificate_type_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_transfers_created",
                schema: "trading",
                table: "fund_certificate_transfers",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_transfers_date_status",
                schema: "trading",
                table: "fund_certificate_transfers",
                columns: new[] { "transfer_date", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_transfers_reference",
                schema: "trading",
                table: "fund_certificate_transfers",
                column: "reference_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_transfers_source",
                schema: "trading",
                table: "fund_certificate_transfers",
                column: "source_portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_transfers_target",
                schema: "trading",
                table: "fund_certificate_transfers",
                column: "target_portfolio_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_types_active",
                schema: "trading",
                table: "fund_certificate_types",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_types_code",
                schema: "trading",
                table: "fund_certificate_types",
                column: "certificate_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_fund_certificate_types_fund_id",
                schema: "trading",
                table: "fund_certificate_types",
                column: "fund_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fund_certificate_balances",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "fund_certificate_transfer_history",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "fund_certificate_transfers",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "fund_certificate_types",
                schema: "trading");
        }
    }
}
