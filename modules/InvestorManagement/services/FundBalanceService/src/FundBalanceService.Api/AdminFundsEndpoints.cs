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

        group.MapPost("/valuation/preview", async (
            ValuationPreviewRequest request,
            HttpContext httpContext,
            IMarketDataClient marketData,
            RabbitMqPublisher publisher,
            IConfiguration config,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.FundId))
            {
                return Results.BadRequest(new { error = "fundId is required" });
            }

            if (request.Positions.Count == 0)
            {
                return Results.BadRequest(new { error = "positions is required" });
            }

            var symbols = request.Positions
                .Select(p => p.Symbol)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            var bearer = httpContext.Request.Headers.Authorization.ToString();
            var token = bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? bearer["Bearer ".Length..].Trim()
                : null;

            var quotes = await marketData.GetLatestQuotesAsync(symbols, token, ct);
            var quoteBySymbol = quotes.ToDictionary(q => q.Symbol.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase);

            var asOf = DateTimeOffset.UtcNow;
            var maxAge = config.GetValue<int?>("MarketDataService:MaxQuoteAgeSeconds") ?? 10;

            var results = new List<ValuationPositionResultDto>(request.Positions.Count);
            decimal total = 0m;
            var usedStale = false;

            foreach (var pos in request.Positions)
            {
                var sym = (pos.Symbol ?? string.Empty).Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(sym)) continue;

                if (!quoteBySymbol.TryGetValue(sym, out var q))
                {
                    continue;
                }

                var ageSeconds = (long)Math.Max(0, (asOf - q.TsUtc).TotalSeconds);
                var isStale = ageSeconds > maxAge;
                usedStale |= isStale;

                var value = pos.Quantity * q.LastPrice;
                total += value;

                results.Add(new ValuationPositionResultDto
                {
                    Symbol = sym,
                    Quantity = pos.Quantity,
                    Price = q.LastPrice,
                    Value = value,
                    TsUtc = q.TsUtc,
                    AgeSeconds = ageSeconds,
                    IsStale = isStale
                });
            }

            var response = new ValuationPreviewResponseDto
            {
                FundId = request.FundId,
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency,
                AsOf = asOf,
                MaxQuoteAgeSeconds = maxAge,
                Positions = results,
                TotalValue = total,
                UsedStaleQuotes = usedStale
            };

            var evt = new NavCalculatedEvent
            {
                FundId = request.FundId,
                Currency = response.Currency,
                NavValue = response.TotalValue,
                AsOf = asOf,
                UsedStaleQuotes = usedStale
            };

            await publisher.PublishAsync($"fund.nav.calculated.{request.FundId}", evt, ct);

            return Results.Ok(response);
        })
        .WithName("PreviewFundValuation");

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

