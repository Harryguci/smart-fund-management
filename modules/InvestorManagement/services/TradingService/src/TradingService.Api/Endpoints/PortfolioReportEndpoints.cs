using System.Security.Claims;
using TradingService.Api.Contracts;
using TradingService.Api.Infrastructure;
using TradingService.Api.Repositories;
using TradingService.Api.Services;

namespace TradingService.Api;

public class PortfolioReportHoldingRow
{
    public string Symbol { get; set; } = string.Empty;
    public string AssetClass { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal AvgCost { get; set; }
    public decimal LastPrice { get; set; }
    public decimal MarketValue { get; set; }
    public decimal Weight { get; set; }
    public decimal CostBasis { get; set; }
    public decimal? UnrealizedPnL => CostBasis != 0 ? MarketValue - CostBasis : null;
    public long? QuoteAgeSeconds { get; set; }
    public bool IsStale { get; set; }
}

public class PortfolioReportData
{
    public Guid PortfolioId { get; set; }
    public string PortfolioName { get; set; } = string.Empty;
    public string? FundId { get; set; }
    public DateTimeOffset AsOf { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal TotalValue { get; set; }
    public decimal TotalCost { get; set; }
    public int PositionCount { get; set; }
    public int StaleQuoteCount { get; set; }
    public List<PortfolioReportHoldingRow> Holdings { get; set; } = new();
}

public static class PortfolioReportEndpoints
{
    public static IEndpointRouteBuilder MapPortfolioReportEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/admin/trading")
            .WithTags("AdminTrading")
            .RequireAuthorization();

        group.MapGet("/portfolios/{portfolioId:guid}/report/export", async (
            Guid portfolioId,
            HttpContext httpContext,
            ITradingRepository repo,
            IMarketDataClient marketData,
            IConfiguration config,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            var query = httpContext.Request.Query;
            var format = (query["format"].FirstOrDefault() ?? "pdf").ToLowerInvariant();

            var positions = await repo.GetPositionsAsync(portfolioId, ct);
            if (positions.Count == 0)
            {
                return Results.NotFound(new { error = "No positions found for this portfolio." });
            }

            // Get live valuation
            var symbols = positions.Select(p => p.Symbol).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var bearer = httpContext.Request.Headers.Authorization.ToString();
            var token = bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? bearer["Bearer ".Length..].Trim()
                : null;

            var quotes = await marketData.GetLatestQuotesAsync(symbols, token, ct);
            var quoteBySymbol = quotes.ToDictionary(q => q.Symbol.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase);

            var asOf = DateTimeOffset.UtcNow;
            var maxAge = config.GetValue<int?>("MarketDataService:MaxQuoteAgeSeconds") ?? 10;

            // Get portfolio info from the repository
            var allPortfolios = await repo.GetPortfoliosAsync(null, ct);
            var portfolio = allPortfolios.FirstOrDefault(p => p.PortfolioId == portfolioId);

            var holdings = new List<PortfolioReportHoldingRow>();
            decimal totalValue = 0m;

            foreach (var pos in positions)
            {
                var sym = (pos.Symbol ?? string.Empty).Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(sym)) continue;

                quoteBySymbol.TryGetValue(sym, out var quote);
                var price = quote?.LastPrice ?? 0m;
                var value = pos.Quantity * price;
                totalValue += value;

                holdings.Add(new PortfolioReportHoldingRow
                {
                    Symbol = sym,
                    AssetClass = pos.AssetClass ?? "Stock",
                    Quantity = pos.Quantity,
                    AvgCost = pos.AvgCost == 0 && !string.IsNullOrEmpty(pos.Symbol) ? 0 : pos.AvgCost,
                    LastPrice = price,
                    MarketValue = value,
                    CostBasis = pos.AvgCost * pos.Quantity,
                    Weight = 0, // Calculated below
                    QuoteAgeSeconds = quote != null ? (long)(asOf - quote.TsUtc).TotalSeconds : null,
                    IsStale = quote != null && (asOf - quote.TsUtc).TotalSeconds > maxAge
                });
            }

            // Compute weights
            foreach (var h in holdings)
            {
                h.Weight = totalValue > 0 ? (h.MarketValue / totalValue) * 100m : 0m;
            }

            holdings = holdings.OrderByDescending(h => h.MarketValue).ToList();

            var reportData = new PortfolioReportData
            {
                PortfolioId = portfolioId,
                PortfolioName = portfolio?.Name ?? portfolioId.ToString(),
                FundId = portfolio?.FundId,
                AsOf = asOf,
                Currency = quotes.FirstOrDefault()?.Currency ?? "USD",
                TotalValue = totalValue,
                TotalCost = holdings.Sum(h => h.CostBasis),
                PositionCount = holdings.Count,
                StaleQuoteCount = holdings.Count(h => h.IsStale),
                Holdings = holdings
            };

            if (format == "csv")
            {
                var csv = PortfolioReportCsvRenderer.Render(reportData);
                return Results.File(csv, "text/csv", $"SmartFund_Portfolio_{portfolioId.ToString("N")[..8]}_{DateTime.UtcNow:yyyyMMdd}.csv");
            }

            if (format == "xlsx" || format == "excel")
            {
                var excelBytes = PortfolioReportExcelRenderer.Render(reportData);
                return Results.File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"SmartFund_Portfolio_{portfolioId.ToString("N")[..8]}_{DateTime.UtcNow:yyyyMMdd}.xlsx");
            }

            // Default: PDF
            var pdfBytes = PortfolioReportPdfRenderer.Render(reportData);
            return Results.File(pdfBytes, "application/pdf",
                $"SmartFund_Portfolio_{portfolioId.ToString("N")[..8]}_{DateTime.UtcNow:yyyyMMdd}.pdf");
        })
        .WithName("ExportPortfolioReport");

        return routes;
    }

    private static readonly HashSet<string> AdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "specialist", "FinanceSpecialist", "Backoffice", "Account"
    };

    private static bool IsAdminOrSpecialist(ClaimsPrincipal user)
    {
        if (AdminRoles.Any(role => user.IsInRole(role))) return true;
        foreach (var claim in user.Claims)
        {
            if (claim.Type is ClaimTypes.Role or "role" or "roles")
            {
                if (AdminRoles.Contains(claim.Value)) return true;
            }
        }
        return false;
    }
}