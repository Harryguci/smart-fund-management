using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentService.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewFieldsToPaymentTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedBy",
                table: "PaymentTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "PaymentTransactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewNote",
                table: "PaymentTransactions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvidenceReference",
                table: "PaymentTransactions",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReviewedBy",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "ReviewNote",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "EvidenceReference",
                table: "PaymentTransactions");
        }
    }
}
