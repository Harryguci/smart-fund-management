using System.Globalization;
using System.Security.Claims;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;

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
