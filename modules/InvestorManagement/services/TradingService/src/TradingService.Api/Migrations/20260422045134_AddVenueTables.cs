using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradingService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddVenueTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "venue_connections",
                schema: "trading",
                columns: table => new
                {
                    venue_id = table.Column<Guid>(type: "uuid", nullable: false),
                    venue_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    venue_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    base_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    api_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    secret_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    api_version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    connection_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    last_connected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error_message = table.Column<string>(type: "text", nullable: true),
                    rate_limit_per_minute = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    updated_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_venue_connections", x => x.venue_id);
                });

            migrationBuilder.CreateTable(
                name: "external_order_mappings",
                schema: "trading",
                columns: table => new
                {
                    mapping_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    venue_id = table.Column<Guid>(type: "uuid", nullable: false),
                    external_order_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    external_order_reference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    status_sync_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    last_synced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_sync_error = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_external_order_mappings", x => x.mapping_id);
                    table.ForeignKey(
                        name: "FK_external_order_mappings_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "trading",
                        principalTable: "orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_external_order_mappings_venue_connections_venue_id",
                        column: x => x.venue_id,
                        principalSchema: "trading",
                        principalTable: "venue_connections",
                        principalColumn: "venue_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_status_updates",
                schema: "trading",
                columns: table => new
                {
                    update_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    external_order_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    venue_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    external_status = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    status_reason = table.Column<string>(type: "text", nullable: true),
                    filled_quantity = table.Column<decimal>(type: "numeric(20,8)", precision: 20, scale: 8, nullable: true),
                    remaining_quantity = table.Column<decimal>(type: "numeric(20,8)", precision: 20, scale: 8, nullable: true),
                    average_price = table.Column<decimal>(type: "numeric(20,8)", precision: 20, scale: 8, nullable: true),
                    update_source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    processed_successfully = table.Column<bool>(type: "boolean", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    raw_update_data = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_status_updates", x => x.update_id);
                    table.ForeignKey(
                        name: "FK_order_status_updates_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "trading",
                        principalTable: "orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_order_status_updates_venue_connections_venue_id",
                        column: x => x.venue_id,
                        principalSchema: "trading",
                        principalTable: "venue_connections",
                        principalColumn: "venue_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "venue_adapters",
                schema: "trading",
                columns: table => new
                {
                    adapter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    venue_id = table.Column<Guid>(type: "uuid", nullable: false),
                    adapter_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    configuration = table.Column<string>(type: "text", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_venue_adapters", x => x.adapter_id);
                    table.ForeignKey(
                        name: "FK_venue_adapters_venue_connections_venue_id",
                        column: x => x.venue_id,
                        principalSchema: "trading",
                        principalTable: "venue_connections",
                        principalColumn: "venue_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_external_order_mappings_external_order_id",
                schema: "trading",
                table: "external_order_mappings",
                column: "external_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_external_order_mappings_order_id",
                schema: "trading",
                table: "external_order_mappings",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_external_order_mappings_venue_external",
                schema: "trading",
                table: "external_order_mappings",
                columns: new[] { "venue_id", "external_order_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_external_order_mappings_venue_id",
                schema: "trading",
                table: "external_order_mappings",
                column: "venue_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_status_updates_order_id",
                schema: "trading",
                table: "order_status_updates",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_status_updates_order_time",
                schema: "trading",
                table: "order_status_updates",
                columns: new[] { "order_id", "received_at" });

            migrationBuilder.CreateIndex(
                name: "ix_order_status_updates_received_at",
                schema: "trading",
                table: "order_status_updates",
                column: "received_at");

            migrationBuilder.CreateIndex(
                name: "ix_order_status_updates_venue_id",
                schema: "trading",
                table: "order_status_updates",
                column: "venue_id");

            migrationBuilder.CreateIndex(
                name: "ix_venue_adapters_enabled",
                schema: "trading",
                table: "venue_adapters",
                column: "is_enabled");

            migrationBuilder.CreateIndex(
                name: "ix_venue_adapters_type",
                schema: "trading",
                table: "venue_adapters",
                column: "adapter_type");

            migrationBuilder.CreateIndex(
                name: "ix_venue_adapters_venue",
                schema: "trading",
                table: "venue_adapters",
                column: "venue_id");

            migrationBuilder.CreateIndex(
                name: "ix_venue_connections_active",
                schema: "trading",
                table: "venue_connections",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_venue_connections_status",
                schema: "trading",
                table: "venue_connections",
                column: "connection_status");

            migrationBuilder.CreateIndex(
                name: "ix_venue_connections_type",
                schema: "trading",
                table: "venue_connections",
                column: "venue_type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "external_order_mappings",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "order_status_updates",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "venue_adapters",
                schema: "trading");

            migrationBuilder.DropTable(
                name: "venue_connections",
                schema: "trading");
        }
    }
}
