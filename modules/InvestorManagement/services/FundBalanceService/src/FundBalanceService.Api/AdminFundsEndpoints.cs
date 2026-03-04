using System.Globalization;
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

        group.MapGet("/net-flows-overview", async (IFundReadRepository repo, CancellationToken ct) =>
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var overview = await repo.GetNetFlowsOverviewAsync(today, ct);
            return Results.Ok(overview);
        })
        .WithName("GetAdminNetFlowsOverview");

        group.MapGet("/flows", async (
            IFundReadRepository repo,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var query = BindFundFlowsQuery(httpContext.Request.Query);
            var flows = await repo.GetFundFlowsAsync(query, ct);
            return Results.Ok(flows);
        })
        .WithName("GetAdminFundFlows");

        return routes;
    }

    private static FundFlowsQuery BindFundFlowsQuery(IQueryCollection query)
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

        return new FundFlowsQuery
        {
            FromDate = ParseDate(query["fromDate"]),
            ToDate = ParseDate(query["toDate"]),
            FundId = query["fundId"],
            TransactionType = query["transactionType"],
            Channel = query["channel"],
            Page = ParseInt(query["page"], 1),
            PageSize = ParseInt(query["pageSize"], 100)
        };
    }
}

