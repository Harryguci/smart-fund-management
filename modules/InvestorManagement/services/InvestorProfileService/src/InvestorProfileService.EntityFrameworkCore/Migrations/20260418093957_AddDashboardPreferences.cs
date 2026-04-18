using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvestorProfileService.Migrations
{
    /// <inheritdoc />
    public partial class AddDashboardPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DashboardPreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InvestorId = table.Column<Guid>(type: "uuid", nullable: false),
                    WatchlistSymbols = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false, defaultValue: "[]"),
                    WidgetLayout = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false, defaultValue: "{}"),
                    SelectedBenchmarks = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false, defaultValue: "[]"),
                    RefreshMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "polling"),
                    DefaultSymbols = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false, defaultValue: "[\"AAPL\",\"IVV\",\"MSFT\"]"),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DashboardPreferences", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DashboardPreferences_InvestorId",
                table: "DashboardPreferences",
                column: "InvestorId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DashboardPreferences");
        }
    }
}
