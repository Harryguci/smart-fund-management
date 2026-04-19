using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FundBalanceService.Api.Migrations
{
    /// <inheritdoc />
    public partial class CreateVotingTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "fund_balance");

            migrationBuilder.CreateTable(
                name: "investor_voting_meetings",
                schema: "fund_balance",
                columns: table => new
                {
                    meeting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fund_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    meeting_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    meeting_date_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    location_details = table.Column<string>(type: "text", nullable: true),
                    virtual_meeting_link = table.Column<string>(type: "text", nullable: true),
                    organizer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    total_invited = table.Column<int>(type: "integer", nullable: true),
                    total_attended = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_voting_meetings", x => x.meeting_id);
                });

            migrationBuilder.CreateTable(
                name: "investor_voting_proposals",
                schema: "fund_balance",
                columns: table => new
                {
                    proposal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fund_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    proposal_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    voting_method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    voting_threshold_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    quorum_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    voting_start_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    voting_end_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    total_eligible_votes = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    total_votes_cast = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    votes_for = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    votes_against = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    votes_abstain = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    result_calculated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    decision_notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_voting_proposals", x => x.proposal_id);
                });



            migrationBuilder.CreateTable(
                name: "investor_meeting_attendance",
                schema: "fund_balance",
                columns: table => new
                {
                    attendance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    meeting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    investor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attendance_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    confirmed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    attended_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    check_in_method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    proxy_investor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_meeting_attendance", x => x.attendance_id);
                    table.ForeignKey(
                        name: "FK_investor_meeting_attendance_investor_voting_meetings_meetin~",
                        column: x => x.meeting_id,
                        principalSchema: "fund_balance",
                        principalTable: "investor_voting_meetings",
                        principalColumn: "meeting_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "investor_voting_eligibility",
                schema: "fund_balance",
                columns: table => new
                {
                    eligibility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proposal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    investor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_eligible = table.Column<bool>(type: "boolean", nullable: false),
                    eligibility_reason = table.Column<string>(type: "text", nullable: true),
                    certificate_units = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    vote_weight = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    snapshot_taken_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_voting_eligibility", x => x.eligibility_id);
                    table.ForeignKey(
                        name: "FK_investor_voting_eligibility_investor_voting_proposals_propo~",
                        column: x => x.proposal_id,
                        principalSchema: "fund_balance",
                        principalTable: "investor_voting_proposals",
                        principalColumn: "proposal_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "investor_voting_options",
                schema: "fund_balance",
                columns: table => new
                {
                    option_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proposal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    option_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    display_label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_voting_options", x => x.option_id);
                    table.ForeignKey(
                        name: "FK_investor_voting_options_investor_voting_proposals_proposal_~",
                        column: x => x.proposal_id,
                        principalSchema: "fund_balance",
                        principalTable: "investor_voting_proposals",
                        principalColumn: "proposal_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "meeting_proposals",
                schema: "fund_balance",
                columns: table => new
                {
                    meeting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proposal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agenda_item_number = table.Column<int>(type: "integer", nullable: false),
                    discussion_minutes = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meeting_proposals", x => new { x.meeting_id, x.proposal_id });
                    table.ForeignKey(
                        name: "FK_meeting_proposals_investor_voting_meetings_meeting_id",
                        column: x => x.meeting_id,
                        principalSchema: "fund_balance",
                        principalTable: "investor_voting_meetings",
                        principalColumn: "meeting_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_meeting_proposals_investor_voting_proposals_proposal_id",
                        column: x => x.proposal_id,
                        principalSchema: "fund_balance",
                        principalTable: "investor_voting_proposals",
                        principalColumn: "proposal_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "investor_votes",
                schema: "fund_balance",
                columns: table => new
                {
                    vote_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proposal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    investor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    option_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vote_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    vote_weight = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false),
                    vote_reason = table.Column<string>(type: "text", nullable: true),
                    submitted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ip_address = table.Column<string>(type: "text", nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_votes", x => x.vote_id);
                    table.ForeignKey(
                        name: "FK_investor_votes_investor_voting_options_option_id",
                        column: x => x.option_id,
                        principalSchema: "fund_balance",
                        principalTable: "investor_voting_options",
                        principalColumn: "option_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_investor_votes_investor_voting_proposals_proposal_id",
                        column: x => x.proposal_id,
                        principalSchema: "fund_balance",
                        principalTable: "investor_voting_proposals",
                        principalColumn: "proposal_id",
                        onDelete: ReferentialAction.Cascade);
                });



            migrationBuilder.CreateIndex(
                name: "IX_investor_meeting_attendance_meeting_id_investor_id",
                schema: "fund_balance",
                table: "investor_meeting_attendance",
                columns: new[] { "meeting_id", "investor_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_investor_votes_idempotency_key",
                schema: "fund_balance",
                table: "investor_votes",
                column: "idempotency_key");

            migrationBuilder.CreateIndex(
                name: "IX_investor_votes_option_id",
                schema: "fund_balance",
                table: "investor_votes",
                column: "option_id");

            migrationBuilder.CreateIndex(
                name: "IX_investor_votes_proposal_id_investor_id",
                schema: "fund_balance",
                table: "investor_votes",
                columns: new[] { "proposal_id", "investor_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_investor_voting_eligibility_proposal_id",
                schema: "fund_balance",
                table: "investor_voting_eligibility",
                column: "proposal_id");

            migrationBuilder.CreateIndex(
                name: "IX_investor_voting_eligibility_proposal_id_investor_id",
                schema: "fund_balance",
                table: "investor_voting_eligibility",
                columns: new[] { "proposal_id", "investor_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_investor_voting_meetings_fund_id_meeting_date_utc",
                schema: "fund_balance",
                table: "investor_voting_meetings",
                columns: new[] { "fund_id", "meeting_date_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_investor_voting_options_proposal_id",
                schema: "fund_balance",
                table: "investor_voting_options",
                column: "proposal_id");

            migrationBuilder.CreateIndex(
                name: "IX_investor_voting_proposals_fund_id_status_voting_end_utc",
                schema: "fund_balance",
                table: "investor_voting_proposals",
                columns: new[] { "fund_id", "status", "voting_end_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_investor_voting_proposals_voting_start_utc_voting_end_utc",
                schema: "fund_balance",
                table: "investor_voting_proposals",
                columns: new[] { "voting_start_utc", "voting_end_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_meeting_proposals_proposal_id",
                schema: "fund_balance",
                table: "meeting_proposals",
                column: "proposal_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "investor_meeting_attendance",
                schema: "fund_balance");

            migrationBuilder.DropTable(
                name: "investor_votes",
                schema: "fund_balance");

            migrationBuilder.DropTable(
                name: "investor_voting_eligibility",
                schema: "fund_balance");

            migrationBuilder.DropTable(
                name: "meeting_proposals",
                schema: "fund_balance");

            migrationBuilder.DropTable(
                name: "investor_voting_options",
                schema: "fund_balance");

            migrationBuilder.DropTable(
                name: "investor_voting_meetings",
                schema: "fund_balance");

            migrationBuilder.DropTable(
                name: "investor_voting_proposals",
                schema: "fund_balance");
        }
    }
}
