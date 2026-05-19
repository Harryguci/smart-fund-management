using System.Globalization;
using System.Security.Claims;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;
using FundBalanceService.Api.Options;
using Microsoft.Extensions.Options;

namespace FundBalanceService.Api;

public static class InvestorBalancesEndpoints
{
    public static IEndpointRouteBuilder MapInvestorBalancesEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/funds")
            .WithTags("InvestorBalances")
            .RequireAuthorization();

        group.MapGet("/balances/summary", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();

            var summary = await repo.GetInvestorWalletSummaryAsync(investorId.Value, ct);
            return Results.Ok(summary);
        })
        .WithName("GetInvestorWalletSummary");

        group.MapGet("/summary", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();

            var summaries = await repo.GetFundSummariesAsync(ct);
            return Results.Ok(summaries);
        })
        .WithName("GetInvestorFundSummaries");

        group.MapGet("/balances/transactions", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();

            var query = BindTransactionsQuery(httpContext.Request.Query);
            var result = await repo.GetInvestorWalletTransactionsAsync(investorId.Value, query, ct);
            return Results.Ok(result);
        })
        .WithName("GetInvestorWalletTransactions");

        group.MapPost("/certificates/issuance", async (
            HttpContext httpContext,
            InvestorCertificateIssueRedeemRequest request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();
            if (request.Units <= 0 || request.Amount <= 0)
            {
                return Results.BadRequest(new { error = "Units and amount must be positive." });
            }

            var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
                ? Guid.NewGuid().ToString("N")
                : request.IdempotencyKey.Trim();
            var fundId = string.IsNullOrWhiteSpace(request.FundId) ? "default-fund" : request.FundId.Trim();

            var movement = await repo.PostInvestorCertificateMovementAsync(
                investorId.Value,
                fundId,
                CertificateMovementType.Issuance,
                request.Units,
                request.Amount,
                string.IsNullOrWhiteSpace(request.Currency) ? "VND" : request.Currency.Trim().ToUpperInvariant(),
                request.ReferenceId,
                idempotencyKey,
                ct);
            return Results.Ok(movement);
        })
        .WithName("IssueInvestorCertificates");

        group.MapPost("/certificates/redemption", async (
            HttpContext httpContext,
            InvestorCertificateIssueRedeemRequest request,
            IFundReadRepository repo,
            IOptions<CertificateLedgerOptions> ledgerOptions,
            CancellationToken ct) =>
        {
            if (!ledgerOptions.Value.AllowInvestorDirectIssuanceRedemption)
            {
                return Results.Json(
                    new { error = "Direct certificate redemption is disabled. Submit a certificate request for admin approval." },
                    statusCode: StatusCodes.Status403Forbidden);
            }

            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();
            if (request.Units <= 0 || request.Amount <= 0)
            {
                return Results.BadRequest(new { error = "Units and amount must be positive." });
            }

            var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
                ? Guid.NewGuid().ToString("N")
                : request.IdempotencyKey.Trim();
            var fundId = string.IsNullOrWhiteSpace(request.FundId) ? "default-fund" : request.FundId.Trim();

            try
            {
                var movement = await repo.PostInvestorCertificateMovementAsync(
                    investorId.Value,
                    fundId,
                    CertificateMovementType.Redemption,
                    request.Units,
                    request.Amount,
                    string.IsNullOrWhiteSpace(request.Currency) ? "VND" : request.Currency.Trim().ToUpperInvariant(),
                    request.ReferenceId,
                    idempotencyKey,
                    ct);
                return Results.Ok(movement);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("RedeemInvestorCertificates");

        group.MapGet("/certificates/positions/me", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();
            var fundId = string.IsNullOrWhiteSpace(httpContext.Request.Query["fundId"])
                ? "default-fund"
                : httpContext.Request.Query["fundId"].ToString().Trim();
            var position = await repo.GetInvestorCertificatePositionAsync(investorId.Value, fundId, ct);
            return Results.Ok(position);
        })
        .WithName("GetMyCertificatePosition");

        group.MapGet("/certificates/positions/me/all", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();
            var positions = await repo.GetInvestorCertificatePositionsAllFundsAsync(investorId.Value, ct);
            return Results.Ok(positions);
        })
        .WithName("GetMyCertificatePositionsAllFunds");

        group.MapPost("/certificates/requests", async (
            HttpContext httpContext,
            InvestorCertificateRequestSubmitDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();
            if (request.Units <= 0 || request.Amount <= 0)
            {
                return Results.BadRequest(new { error = "Units and amount must be positive." });
            }

            var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
                ? Guid.NewGuid().ToString("N")
                : request.IdempotencyKey.Trim();
            var submit = new InvestorCertificateRequestSubmitDto
            {
                Type = request.Type,
                FundId = string.IsNullOrWhiteSpace(request.FundId) ? "default-fund" : request.FundId.Trim(),
                Units = request.Units,
                Amount = request.Amount,
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "VND" : request.Currency.Trim().ToUpperInvariant(),
                ReferenceId = request.ReferenceId,
                IdempotencyKey = idempotencyKey,
                Note = request.Note
            };

            var created = await repo.CreateInvestorCertificateRequestAsync(submit, investorId.Value, ct);
            return Results.Ok(created);
        })
        .WithName("SubmitInvestorCertificateRequest");

        group.MapGet("/certificates/movements/me", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = ResolveInvestorId(httpContext.User);
            if (investorId is null) return Results.Forbid();
            var fundId = httpContext.Request.Query.TryGetValue("fundId", out var fundIdValues)
                && !string.IsNullOrWhiteSpace(fundIdValues.ToString())
                    ? fundIdValues.ToString().Trim()
                    : null;
            var page = int.TryParse(httpContext.Request.Query["page"], out var parsedPage) ? parsedPage : 1;
            var pageSize = int.TryParse(httpContext.Request.Query["pageSize"], out var parsedPageSize) ? parsedPageSize : 20;
            var movements = await repo.GetInvestorCertificateMovementsAsync(investorId.Value, fundId, page, pageSize, ct);
            return Results.Ok(movements);
        })
        .WithName("GetMyCertificateMovements");

        return routes;
    }

    private static Guid? ResolveInvestorId(ClaimsPrincipal user)
    {
        var claim =
            user.FindFirst("sub")?.Value ??
            user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(claim, out var investorId) ? investorId : null;
    }

    private static InvestorWalletTransactionsQuery BindTransactionsQuery(IQueryCollection query)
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
}
