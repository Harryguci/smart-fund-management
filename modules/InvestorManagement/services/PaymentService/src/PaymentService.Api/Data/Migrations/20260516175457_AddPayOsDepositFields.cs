using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentService.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPayOsDepositFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DepositFlow",
                table: "PaymentTransactions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PayOsOrderCode",
                table: "PaymentTransactions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderRawStatus",
                table: "PaymentTransactions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresManualReview",
                table: "PaymentTransactions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TransferReference",
                table: "PaymentTransactions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WebhookReceivedAt",
                table: "PaymentTransactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PayOsOrderCode",
                table: "PaymentTransactions",
                column: "PayOsOrderCode",
                unique: true,
                filter: "\"PayOsOrderCode\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_PayOsOrderCode",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "DepositFlow",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "PayOsOrderCode",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "ProviderRawStatus",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "RequiresManualReview",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "TransferReference",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "WebhookReceivedAt",
                table: "PaymentTransactions");
        }
    }
}
