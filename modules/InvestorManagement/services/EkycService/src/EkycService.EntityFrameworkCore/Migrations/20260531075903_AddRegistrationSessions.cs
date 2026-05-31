using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EkycService.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RegistrationSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    FullName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IdentityNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DateOfBirth = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Street = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    City = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Province = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    PostalCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Country = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    DocumentFileName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DocumentContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    DocumentImage = table.Column<byte[]>(type: "bytea", nullable: true),
                    DocumentFaceTemplate = table.Column<byte[]>(type: "bytea", nullable: true),
                    DocumentFaceDetected = table.Column<bool>(type: "boolean", nullable: false),
                    ActiveTrackerId = table.Column<Guid>(type: "uuid", nullable: true),
                    FaceVerified = table.Column<bool>(type: "boolean", nullable: false),
                    BestSimilarityScore = table.Column<float>(type: "real", nullable: true),
                    RequiredDirections = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CompletedDirections = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CompletionToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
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
                    table.PrimaryKey("PK_RegistrationSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegistrationVerificationAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Direction = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Succeeded = table.Column<bool>(type: "boolean", nullable: false),
                    SimilarityScore = table.Column<float>(type: "real", nullable: false),
                    ImageBytes = table.Column<byte[]>(type: "bytea", nullable: true),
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
                    table.PrimaryKey("PK_RegistrationVerificationAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistrationVerificationAttempts_RegistrationSessions_Sessi~",
                        column: x => x.SessionId,
                        principalTable: "RegistrationSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationVerificationAttempts_SessionId",
                table: "RegistrationVerificationAttempts",
                column: "SessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegistrationVerificationAttempts");

            migrationBuilder.DropTable(
                name: "RegistrationSessions");
        }
    }
}
