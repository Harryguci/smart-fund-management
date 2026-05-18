using System.Globalization;
using System.Security.Claims;
using System.Security.Principal;
using System.Text;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;

namespace FundBalanceService.Api;

public static class AdminFundsEndpoints
{
    public static IEndpointRouteBuilder MapAdminFundsEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/admin/funds")
            .WithTags("AdminFunds")
            .RequireAuthorization();

        group.MapGet("/summary", async (IFundReadRepository repo, CancellationToken ct) =>
        {
            var summaries = await repo.GetFundSummariesAsync(ct);
            return Results.Ok(summaries);
        })
        .WithName("GetAdminFundSummaries");

        group.MapGet("/{fundId}", async (string fundId, IFundReadRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(fundId))
            {
                return Results.BadRequest(new { error = "fundId is required." });
            }

            var fund = await repo.GetFundByIdAsync(fundId, includeDeleted: false, ct);
            return fund is null ? Results.NotFound() : Results.Ok(fund);
        })
        .WithName("GetAdminFundById");

        group.MapPost("/", async (
            HttpContext httpContext,
            CreateFundRequestDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            try
            {
                var created = await repo.CreateFundAsync(request, actorId.Value, ct);
                return Results.Created($"/api/admin/funds/{created.FundId}", created);
            }
            catch (Exception ex) when (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Conflict(new { error = $"Fund with ID '{request.FundId}' already exists." });
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("CreateFund");

        group.MapPut("/{fundId}", async (
            HttpContext httpContext,
            string fundId,
            UpdateFundRequestDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            try
            {
                var updated = await repo.UpdateFundAsync(fundId, request, actorId.Value, ct);
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("UpdateFund");

        group.MapDelete("/{fundId}", async (
            HttpContext httpContext,
            string fundId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            try
            {
                var deleted = await repo.SoftDeleteFundAsync(fundId, actorId.Value, ct);
                return deleted is null ? Results.NotFound() : Results.Ok(deleted);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("SoftDeleteFund");

        // Investor Voting Endpoints
        group.MapPost("/voting/proposals", async (
            HttpContext httpContext,
            VotingProposalCreateDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            // Validate voting dates
            if (request.VotingEndUtc <= request.VotingStartUtc)
            {
                return Results.BadRequest(new { error = "Voting end date must be after voting start date." });
            }

            if (request.VotingThresholdPercent < 0 || request.VotingThresholdPercent > 100)
            {
                return Results.BadRequest(new { error = "Voting threshold must be between 0 and 100 percent." });
            }

            if (request.QuorumPercent < 0 || request.QuorumPercent > 100)
            {
                return Results.BadRequest(new { error = "Quorum must be between 0 and 100 percent." });
            }

            try
            {
                var created = await repo.CreateVotingProposalAsync(request, actorId.Value, ct);
                return Results.Created($"/api/admin/funds/voting/proposals/{created.ProposalId}", created);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("CreateVotingProposal");

        group.MapGet("/voting/proposals", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            [AsParameters] VotingProposalsQuery query,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var proposals = await repo.GetVotingProposalsAsync(query, ct);
                return Results.Ok(proposals);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetVotingProposals");

        group.MapGet("/voting/proposals/{proposalId}", async (
            HttpContext httpContext,
            Guid proposalId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var proposal = await repo.GetVotingProposalByIdAsync(proposalId, ct);
                return proposal is null ? Results.NotFound() : Results.Ok(proposal);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetVotingProposalById");

        group.MapPost("/voting/proposals/{proposalId}/publish", async (
            HttpContext httpContext,
            Guid proposalId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            try
            {
                var updated = await repo.PublishVotingProposalAsync(proposalId, actorId.Value, ct);
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("PublishVotingProposal");

        group.MapPost("/voting/proposals/{proposalId}/close", async (
            HttpContext httpContext,
            Guid proposalId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            try
            {
                var result = await repo.CloseVotingProposalAsync(proposalId, actorId.Value, ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("CloseVotingProposal");

        group.MapGet("/voting/proposals/{proposalId}/results", async (
            HttpContext httpContext,
            Guid proposalId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var results = await repo.GetVotingProposalResultsAsync(proposalId, ct);
                return results is null ? Results.NotFound() : Results.Ok(results);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetVotingProposalResults");

        group.MapGet("/voting/proposals/{proposalId}/votes", async (
            HttpContext httpContext,
            Guid proposalId,
            IFundReadRepository repo,
            [AsParameters] VotesQuery query,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var votes = await repo.GetVotingProposalVotesAsync(proposalId, query, ct);
                return Results.Ok(votes);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetVotingProposalVotes");

        // Investor Meeting Endpoints
        group.MapPost("/meetings", async (
            HttpContext httpContext,
            InvestorMeetingCreateDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            if (request.MeetingDateUtc <= DateTime.UtcNow)
            {
                return Results.BadRequest(new { error = "Meeting date must be in the future." });
            }

            try
            {
                var created = await repo.CreateInvestorMeetingAsync(request, actorId.Value, ct);
                return Results.Created($"/api/admin/funds/meetings/{created.MeetingId}", created);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("CreateInvestorMeeting");

        group.MapGet("/meetings", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            [AsParameters] InvestorMeetingsQuery query,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var meetings = await repo.GetInvestorMeetingsAsync(query, ct);
                return Results.Ok(meetings);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetInvestorMeetings");

        group.MapPost("/meetings/{meetingId}/attendance", async (
            HttpContext httpContext,
            Guid meetingId,
            MeetingAttendanceUpdateDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            try
            {
                var attendance = await repo.UpdateMeetingAttendanceAsync(meetingId, request, actorId.Value, ct);
                return attendance is null ? Results.NotFound() : Results.Ok(attendance);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("UpdateMeetingAttendance");

        // Investor Voting (Investor-facing endpoints)
        var investorVotingGroup = routes.MapGroup("/api/funds")
            .WithTags("InvestorVoting")
            .RequireAuthorization();

        investorVotingGroup.MapGet("/voting/proposals/me", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            [AsParameters] InvestorVotingProposalsQuery query,
            CancellationToken ct) =>
        {
            var investorId = ResolveUserId(httpContext.User);
            if (investorId is null) return Results.Forbid();

            try
            {
                var proposals = await repo.GetInvestorVotingProposalsAsync(investorId.Value, query, ct);
                return Results.Ok(proposals);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetInvestorVotingProposals");

        investorVotingGroup.MapPost("/voting/proposals/{proposalId}/vote", async (
            HttpContext httpContext,
            Guid proposalId,
            CastVoteDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveUserId(httpContext.User);
            if (investorId is null) return Results.Forbid();

            if (string.IsNullOrWhiteSpace(request.OptionValue))
            {
                return Results.BadRequest(new { error = "Vote option is required." });
            }

            var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = httpContext.Request.Headers.UserAgent.ToString();

            try
            {
                var vote = await repo.CastVoteAsync(proposalId, investorId.Value, request, ipAddress, userAgent, ct);
                return Results.Ok(vote);
            }
            catch (Exception ex) when (ex.Message.Contains("already voted", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Conflict(new { error = "You have already voted on this proposal." });
            }
            catch (Exception ex) when (ex.Message.Contains("not eligible", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Forbid();
            }
            catch (Exception ex) when (ex.Message.Contains("voting closed", StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest(new { error = "Voting is closed for this proposal." });
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("CastVote");

        investorVotingGroup.MapGet("/voting/proposals/{proposalId}/my-vote", async (
            HttpContext httpContext,
            Guid proposalId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveUserId(httpContext.User);
            if (investorId is null) return Results.Forbid();

            try
            {
                var vote = await repo.GetInvestorVoteAsync(proposalId, investorId.Value, ct);
                return vote is null ? Results.NotFound() : Results.Ok(vote);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetInvestorVote");

        group.MapPost("/certificates/requests", async (
            HttpContext httpContext,
            AdminCertificateRequestCreateDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();
            if (request.Units <= 0 || request.Amount <= 0)
            {
                return Results.BadRequest(new { error = "Units and amount must be positive." });
            }

            var normalized = new AdminCertificateRequestCreateDto
            {
                InvestorId = request.InvestorId,
                FundId = string.IsNullOrWhiteSpace(request.FundId) ? "default-fund" : request.FundId.Trim(),
                Type = request.Type,
                Units = request.Units,
                Amount = request.Amount,
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "VND" : request.Currency.Trim().ToUpperInvariant(),
                ReferenceId = request.ReferenceId,
                Note = request.Note,
                IdempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey) ? Guid.NewGuid().ToString("N") : request.IdempotencyKey.Trim()
            };

            var created = await repo.CreateCertificateRequestAsync(normalized, actorId.Value, ct);
            return Results.Ok(created);
        })
        .WithName("CreateAdminCertificateRequest");

        group.MapGet("/certificates/requests", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            [AsParameters] AdminCertificateRequestsQuery query,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var requests = await repo.GetCertificateRequestsAsync(query, ct);
            return Results.Ok(requests);
        })
        .WithName("GetAdminCertificateRequests");

        group.MapPost("/certificates/requests/{requestId:guid}/approve", async (
            HttpContext httpContext,
            Guid requestId,
            AdminCertificateRequestDecisionDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var reviewerId = ResolveUserId(httpContext.User);
            if (reviewerId is null) return Results.Forbid();

            try
            {
                var updated = await repo.ApproveCertificateRequestAsync(requestId, reviewerId.Value, request.Note?.Trim(), ct);
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("ApproveAdminCertificateRequest");

        group.MapPost("/certificates/requests/{requestId:guid}/reject", async (
            HttpContext httpContext,
            Guid requestId,
            AdminCertificateRequestDecisionDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var reviewerId = ResolveUserId(httpContext.User);
            if (reviewerId is null) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(request.Note))
            {
                return Results.BadRequest(new { error = "Rejection note is required." });
            }

            var updated = await repo.RejectCertificateRequestAsync(requestId, reviewerId.Value, request.Note.Trim(), ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("RejectAdminCertificateRequest");

        group.MapPost("/certificates/requests/{requestId:guid}/execute", async (
            HttpContext httpContext,
            Guid requestId,
            AdminCertificateRequestDecisionDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var executorId = ResolveUserId(httpContext.User);
            if (executorId is null) return Results.Forbid();

            try
            {
                var updated = await repo.ExecuteCertificateRequestAsync(requestId, executorId.Value, request.Note?.Trim(), ct);
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("ExecuteAdminCertificateRequest");

        group.MapGet("/certificates/positions", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            if (!Guid.TryParse(httpContext.Request.Query["investorId"], out var investorId))
            {
                return Results.BadRequest(new { error = "investorId is required and must be a valid GUID." });
            }

            var fundId = string.IsNullOrWhiteSpace(httpContext.Request.Query["fundId"])
                ? "default-fund"
                : httpContext.Request.Query["fundId"].ToString().Trim();
            var position = await repo.GetInvestorCertificatePositionForAdminAsync(investorId, fundId, ct);
            return Results.Ok(position);
        })
        .WithName("GetAdminCertificatePosition");

        group.MapGet("/certificates/movements", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            if (!Guid.TryParse(httpContext.Request.Query["investorId"], out var investorId))
            {
                return Results.BadRequest(new { error = "investorId is required and must be a valid GUID." });
            }

            var fundId = string.IsNullOrWhiteSpace(httpContext.Request.Query["fundId"])
                ? "default-fund"
                : httpContext.Request.Query["fundId"].ToString().Trim();
            var page = int.TryParse(httpContext.Request.Query["page"], out var parsedPage) ? Math.Max(1, parsedPage) : 1;
            var pageSize = int.TryParse(httpContext.Request.Query["pageSize"], out var parsedPageSize) ? Math.Clamp(parsedPageSize, 1, 100) : 20;

            var movements = await repo.GetInvestorCertificateMovementsForAdminAsync(investorId, fundId, page, pageSize, ct);
            return Results.Ok(movements);
        })
        .WithName("GetAdminCertificateMovements");

        group.MapGet("/certificates/cap-table", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            [AsParameters] FundCapTableQuery query,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            query.FundId = string.IsNullOrWhiteSpace(query.FundId) ? "default-fund" : query.FundId.Trim();
            query.Page = Math.Max(1, query.Page);
            query.PageSize = Math.Clamp(query.PageSize, 1, 500);

            var response = await repo.GetFundCertificateCapTableAsync(query, ct);
            return Results.Ok(response);
        })
        .WithName("GetAdminCertificateCapTable");

        group.MapGet("/certificates/ledger-reconciliation", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var fundId = string.IsNullOrWhiteSpace(httpContext.Request.Query["fundId"])
                ? null
                : httpContext.Request.Query["fundId"].ToString().Trim();
            var rows = await repo.GetCertificateLedgerReconciliationAsync(fundId, ct);
            return Results.Ok(rows);
        })
        .WithName("GetAdminCertificateLedgerReconciliation");

        // ──────────────────────────────────────────────
        //  Wallet Management Endpoints
        // ──────────────────────────────────────────────

        group.MapGet("/wallets/summary", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            if (!Guid.TryParse(httpContext.Request.Query["investorId"], out var investorId))
            {
                return Results.BadRequest(new { error = "investorId is required and must be a valid GUID." });
            }

            var summary = await repo.GetInvestorWalletSummaryAsync(investorId, ct);
            return Results.Ok(summary);
        })
        .WithName("GetAdminInvestorWalletSummary");

        group.MapGet("/wallets/transactions", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            if (!Guid.TryParse(httpContext.Request.Query["investorId"], out var investorId))
            {
                return Results.BadRequest(new { error = "investorId is required and must be a valid GUID." });
            }

            var query = BindWalletTransactionsQuery(httpContext.Request.Query);
            var transactions = await repo.GetInvestorWalletTransactionsAsync(investorId, query, ct);
            return Results.Ok(transactions);
        })
        .WithName("GetAdminInvestorWalletTransactions");

        group.MapGet("/wallets/transactions/export", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            if (!Guid.TryParse(httpContext.Request.Query["investorId"], out var investorId))
            {
                return Results.BadRequest(new { error = "investorId is required and must be a valid GUID." });
            }

            var query = BindWalletTransactionsQuery(httpContext.Request.Query);
            var transactions = await repo.GetInvestorWalletTransactionsExportAsync(investorId, query, ct);
            var csv = BuildWalletTransactionsCsv(transactions);
            var filename = $"wallet-history-{investorId}-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
            return Results.File(Encoding.UTF8.GetBytes(csv), "text/csv; charset=utf-8", filename);
        })
        .WithName("ExportAdminInvestorWalletTransactions");

        group.MapPost("/wallets/adjustments", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            InvestorWalletAdjustmentRequestDto request,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            var investorIdValue = httpContext.Request.Query["investorId"].ToString();
            if (!Guid.TryParse(investorIdValue, out var investorId))
            {
                return Results.BadRequest(new { error = "investorId is required and must be a valid GUID." });
            }

            var adjustedBy = ResolveUserId(httpContext.User);
            if (adjustedBy is null)
            {
                return Results.Unauthorized();
            }

            try
            {
                var result = await repo.AdjustInvestorWalletAsync(investorId, request, adjustedBy.Value, ct);
                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("AdjustAdminInvestorWallet");

        // ──────────────────────────────────────────────
        //  NAV & Fund Flow Analytics Endpoints
        // ──────────────────────────────────────────────

        // GET /api/admin/funds/{fundId}/nav/history
        group.MapGet("/{fundId}/nav/history", async (
            HttpContext httpContext,
            string fundId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            var query = new NavHistoryQueryDto
            {
                FromDate = DateTime.TryParse(httpContext.Request.Query["fromDate"], out var from)
                    ? from : null,
                ToDate = DateTime.TryParse(httpContext.Request.Query["toDate"], out var to)
                    ? to : null,
                Page = int.TryParse(httpContext.Request.Query["page"], out var page)
                    ? Math.Max(1, page) : 1,
                PageSize = int.TryParse(httpContext.Request.Query["pageSize"], out var ps)
                    ? Math.Clamp(ps, 1, 200) : 20
            };

            try
            {
                var history = await repo.GetNavHistoryAsync(fundId, query, ct);
                return Results.Ok(history);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetFundNavHistory");

        // POST /api/admin/funds/{fundId}/nav/trigger
        group.MapPost("/{fundId}/nav/trigger", async (
            HttpContext httpContext,
            string fundId,
            NavTriggerRequestDto request,
            INavTriggerService navTrigger,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var success = await navTrigger.TriggerNavCalculationAsync(fundId, request.TradingDate, ct);
                return success
                    ? Results.Ok(new { message = "NAV calculation triggered successfully." })
                    : Results.StatusCode(502); // Bad Gateway - AccountingService unavailable
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("TriggerFundNavCalculation");

        // GET /api/admin/funds/{fundId}/flow-analytics
        group.MapGet("/{fundId}/flow-analytics", async (
            HttpContext httpContext,
            string fundId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var analytics = await repo.GetFundFlowAnalyticsAsync(fundId, ct);
                return Results.Ok(analytics);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetFundFlowAnalytics");
        // GET /api/admin/funds/dashboard/chart
        group.MapGet("/dashboard/chart", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            try
            {
                var months = int.TryParse(httpContext.Request.Query["months"], out var m) ? Math.Max(1, m) : 6;
                var chartData = await repo.GetAdminDashboardChartAsync(months, ct);
                return Results.Ok(chartData);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("GetAdminDashboardChart");

        return routes;
    }

    // Helper methods
    private static Guid? ResolveUserId(ClaimsPrincipal user)
    {
        var claim = user.FindFirst("sub")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var userId) ? userId : null;
    }

    private static readonly HashSet<string> CertificateAdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin",
        "specialist",
        "FinanceSpecialist",
        "Backoffice",
        "Account"
    };

    private static bool IsAdminOrSpecialist(ClaimsPrincipal user)
    {
        static IEnumerable<string> EnumerateRoleClaims(IPrincipal principal)
        {
            if (principal is not ClaimsPrincipal claimsPrincipal) yield break;
            foreach (var claim in claimsPrincipal.Claims)
            {
                if (claim.Type is ClaimTypes.Role or "role" or "roles")
                {
                    yield return claim.Value;
                }
            }
        }

        return CertificateAdminRoles.Any(role => user.IsInRole(role))
            || EnumerateRoleClaims(user).Any(role => CertificateAdminRoles.Contains(role));
    }

    private static InvestorWalletTransactionsQuery BindWalletTransactionsQuery(IQueryCollection query)
    {
        DateOnly? ParseDate(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)
                ? d
                : null;
        }

        int ParseInt(string? value, int defaultValue)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)
                ? i
                : defaultValue;
        }

        return new InvestorWalletTransactionsQuery
        {
            FromDate = ParseDate(query["fromDate"]),
            ToDate = ParseDate(query["toDate"]),
            Currency = query["currency"],
            Page = ParseInt(query["page"], 1),
            PageSize = ParseInt(query["pageSize"], 20)
        };
    }

    private static string BuildWalletTransactionsCsv(IReadOnlyList<InvestorWalletTransactionDto> transactions)
    {
        static string Escape(string? value)
        {
            var text = value ?? string.Empty;
            if (text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r'))
            {
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            }

            return text;
        }

        var sb = new StringBuilder();
        sb.AppendLine("TransactionId,InvestorId,Amount,Currency,Provider,Method,Note,ReferenceId,OccurredAtUtc,CreditedAtUtc");

        foreach (var item in transactions)
        {
            sb.AppendLine(string.Join(",",
                Escape(item.TransactionId.ToString()),
                Escape(item.InvestorId.ToString()),
                Escape(item.Amount.ToString(CultureInfo.InvariantCulture)),
                Escape(item.Currency),
                Escape(item.Provider),
                Escape(item.Method),
                Escape(item.Note),
                Escape(item.ReferenceId),
                Escape(item.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture)),
                Escape(item.CreditedAtUtc.ToString("O", CultureInfo.InvariantCulture))));
        }

        return sb.ToString();
    }
}
