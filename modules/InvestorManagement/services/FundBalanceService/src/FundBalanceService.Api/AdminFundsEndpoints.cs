using System.Globalization;
using System.Security.Claims;
using System.Security.Principal;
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

        // Existing certificate endpoints (kept for reference)
        // ... (existing certificate endpoints remain unchanged)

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
}