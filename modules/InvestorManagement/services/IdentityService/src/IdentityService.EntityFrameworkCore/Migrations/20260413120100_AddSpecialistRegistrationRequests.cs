using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityService.Migrations;

/// <inheritdoc />
public partial class AddSpecialistRegistrationRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AppSpecialistRegistrationRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Department = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                ProcessedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                ProcessedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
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
                table.PrimaryKey("PK_AppSpecialistRegistrationRequests", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AppSpecialistRegistrationRequests_Status",
            table: "AppSpecialistRegistrationRequests",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_AppSpecialistRegistrationRequests_UserId",
            table: "AppSpecialistRegistrationRequests",
            column: "UserId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AppSpecialistRegistrationRequests");
    }
}
