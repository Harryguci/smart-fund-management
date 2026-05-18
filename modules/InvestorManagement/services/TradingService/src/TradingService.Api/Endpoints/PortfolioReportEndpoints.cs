using System.Globalization;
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

public class PortfolioReportAllocationRow
{
    public string AssetClass { get; set; } = string.Empty;
    public decimal MarketValue { get; set; }
    public decimal Weight { get; set; }
}

public class PortfolioReportTransactionRow
{
    public DateTime Date { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public decimal Shares { get; set; }
    public decimal Price { get; set; }
    public decimal NetValue { get; set; }
    public string Rationale { get; set; } = string.Empty;
}

public class PortfolioReportMoneyFlowRow
{
    public DateTime Date { get; set; }
    public string EntryType { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Description { get; set; } = string.Empty;
    public bool IsSystemGenerated { get; set; }
}

public class PortfolioReportData
{
    public Guid PortfolioId { get; set; }
    public string PortfolioName { get; set; } = string.Empty;
    public string? FundId { get; set; }
    public string? FundName { get; set; }
    public string PeriodLabel { get; set; } = string.Empty;
    public DateTimeOffset AsOf { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal TotalValue { get; set; }
    public decimal TotalCost { get; set; }
    public int PositionCount { get; set; }
    public int StaleQuoteCount { get; set; }
    public decimal NavPerCertificate { get; set; }
    public decimal FundReturnPct { get; set; }
    public decimal BenchmarkReturnPct { get; set; }
    public string BenchmarkName { get; set; } = "VN-Index";
    public List<PortfolioReportHoldingRow> Holdings { get; set; } = new();
    public List<PortfolioReportAllocationRow> Allocations { get; set; } = new();
    public List<PortfolioReportTransactionRow> Transactions { get; set; } = new();
    public List<PortfolioReportMoneyFlowRow> MoneyFlows { get; set; } = new();
    public int BuyCount { get; set; }
    public int SellCount { get; set; }
    public decimal BuyTotalValue { get; set; }
    public decimal SellTotalValue { get; set; }
    public decimal ManualInTotal { get; set; }
    public decimal ManualOutTotal { get; set; }
    public decimal NetMoneyFlow { get; set; }
    public decimal OpeningCashBalance { get; set; }
    public decimal ClosingCashBalance { get; set; }
    public decimal RealizedPnL { get; set; }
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

            var q = httpContext.Request.Query;
            var format = (q["format"].FirstOrDefault() ?? "pdf").ToLowerInvariant();

            // Parse date range for the report period
            DateTime? fromDate = DateTime.TryParse(q["fromDate"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var fd) ? fd : null;
            DateTime? toDate = DateTime.TryParse(q["toDate"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var td) ? td : null;

            var bearer = httpContext.Request.Headers.Authorization.ToString();
            var token = bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? bearer["Bearer ".Length..].Trim()
                : null;

            var asOf = DateTimeOffset.UtcNow;
            var maxAge = config.GetValue<int?>("MarketDataService:MaxQuoteAgeSeconds") ?? 10;

            // Get portfolio info
            var allPortfolios = await repo.GetPortfoliosAsync(null, ct);
            var portfolio = allPortfolios.FirstOrDefault(p => p.PortfolioId == portfolioId);

            // Get positions
            var positions = await repo.GetPositionsAsync(portfolioId, ct);

            // Get live quotes
            var symbols = positions.Select(p => p.Symbol)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var quotes = symbols.Count > 0
                ? await marketData.GetLatestQuotesAsync(symbols, token, ct)
                : new List<MarketQuoteDto>();
            var quoteBySymbol = quotes.ToDictionary(q => q.Symbol.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase);

            // --- Build holdings ---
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
                    Weight = 0,
                    QuoteAgeSeconds = quote != null ? (long)(asOf - quote.TsUtc).TotalSeconds : null,
                    IsStale = quote != null && (asOf - quote.TsUtc).TotalSeconds > maxAge
                });
            }

            foreach (var h in holdings)
                h.Weight = totalValue > 0 ? (h.MarketValue / totalValue) * 100m : 0m;

            holdings = holdings.OrderByDescending(h => h.MarketValue).ToList();

            // --- Build allocations by asset class ---
            var allocations = holdings
                .GroupBy(h => h.AssetClass)
                .Select(g => new PortfolioReportAllocationRow
                {
                    AssetClass = g.Key,
                    MarketValue = g.Sum(h => h.MarketValue),
                    Weight = g.Sum(h => h.Weight)
                })
                .OrderByDescending(a => a.MarketValue)
                .ToList();

            // --- Build money flows from ledger ---
            var flowQuery = new PortfolioMoneyFlowQuery(
                portfolioId,
                fromDate.HasValue ? new DateTimeOffset(fromDate.Value, TimeSpan.Zero) : null,
                toDate.HasValue ? new DateTimeOffset(toDate.Value, TimeSpan.Zero) : null,
                null,
                null);

            var ledgerFlows = await repo.GetPortfolioMoneyFlowsAsync(flowQuery, ct);
            var cashBalance = await repo.GetCashBalanceAsync(portfolioId, ct);
            var transactions = new List<PortfolioReportTransactionRow>();
            var moneyFlows = new List<PortfolioReportMoneyFlowRow>();
            int buyCount = 0, sellCount = 0;
            decimal buyTotal = 0m, sellTotal = 0m, realizedPnL = 0m, manualInTotal = 0m, manualOutTotal = 0m;

            foreach (var flow in ledgerFlows.OrderBy(f => f.OccurredAt))
            {
                var description = flow.EntryType switch
                {
                    "CapitalContribution" => flow.Source ?? "Capital contribution",
                    "CapitalWithdrawal" => flow.Reason ?? "Capital withdrawal",
                    "TradeBuy" => flow.Notes ?? "Trade buy execution",
                    "TradeSell" => flow.Notes ?? "Trade sell execution",
                    _ => flow.Notes ?? flow.EntryType
                };

                moneyFlows.Add(new PortfolioReportMoneyFlowRow
                {
                    Date = flow.OccurredAt,
                    EntryType = flow.EntryType,
                    Direction = flow.Direction,
                    Amount = flow.Amount,
                    Currency = flow.Currency,
                    Description = description,
                    IsSystemGenerated = flow.IsSystemGenerated
                });

                if (string.Equals(flow.EntryType, "TradeBuy", StringComparison.OrdinalIgnoreCase))
                {
                    buyCount++;
                    buyTotal += flow.Amount;
                    transactions.Add(new PortfolioReportTransactionRow
                    {
                        Date = flow.OccurredAt,
                        Symbol = "CASH",
                        Side = "Buy",
                        Shares = 0,
                        Price = 0,
                        NetValue = flow.Amount,
                        Rationale = description
                    });
                }
                else if (string.Equals(flow.EntryType, "TradeSell", StringComparison.OrdinalIgnoreCase))
                {
                    sellCount++;
                    sellTotal += flow.Amount;
                    transactions.Add(new PortfolioReportTransactionRow
                    {
                        Date = flow.OccurredAt,
                        Symbol = "CASH",
                        Side = "Sell",
                        Shares = 0,
                        Price = 0,
                        NetValue = flow.Amount,
                        Rationale = description
                    });
                }
                else if (string.Equals(flow.Direction, "In", StringComparison.OrdinalIgnoreCase))
                {
                    manualInTotal += flow.Amount;
                }
                else
                {
                    manualOutTotal += flow.Amount;
                }
            }

            transactions = transactions.OrderBy(t => t.Date).ToList();
            moneyFlows = moneyFlows.OrderBy(t => t.Date).ToList();
            var netMoneyFlow = moneyFlows.Sum(flow =>
                string.Equals(flow.Direction, "In", StringComparison.OrdinalIgnoreCase) ? flow.Amount : -flow.Amount);
            var closingCashBalance = cashBalance?.Balance ?? 0m;
            var openingCashBalance = closingCashBalance - netMoneyFlow;

            // --- NAV per certificate (placeholder - would come from FundBalanceService) ---
            var navPerCert = totalValue > 0 && positions.Count > 0 ? 10_000m : 0m;

            // --- Period label ---
            var periodLabel = (fromDate.HasValue && toDate.HasValue)
                ? $"{fromDate:dd MMM} – {toDate:dd MMM yyyy}"
                : $"Current as of {asOf:yyyy-MM-dd}";

            var reportData = new PortfolioReportData
            {
                PortfolioId = portfolioId,
                PortfolioName = portfolio?.Name ?? portfolioId.ToString(),
                FundId = portfolio?.FundId,
                FundName = portfolio?.FundId ?? portfolio?.Name ?? string.Empty,
                PeriodLabel = periodLabel,
                AsOf = asOf,
                Currency = quotes.FirstOrDefault()?.Currency ?? "USD",
                TotalValue = totalValue,
                TotalCost = holdings.Sum(h => h.CostBasis),
                PositionCount = holdings.Count,
                StaleQuoteCount = holdings.Count(h => h.IsStale),
                NavPerCertificate = navPerCert,
                FundReturnPct = 0m, // Would require historical NAV comparison
                BenchmarkReturnPct = 0m, // Would require benchmark index data
                BenchmarkName = "VN-Index",
                Holdings = holdings,
                Allocations = allocations,
                Transactions = transactions,
                MoneyFlows = moneyFlows,
                BuyCount = buyCount,
                SellCount = sellCount,
                BuyTotalValue = buyTotal,
                SellTotalValue = sellTotal,
                ManualInTotal = manualInTotal,
                ManualOutTotal = manualOutTotal,
                NetMoneyFlow = netMoneyFlow,
                OpeningCashBalance = openingCashBalance,
                ClosingCashBalance = closingCashBalance,
                RealizedPnL = realizedPnL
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

            if (format == "html")
            {
                var html = PortfolioReportHtmlRenderer.Render(reportData);
                var htmlBytes = System.Text.Encoding.UTF8.GetBytes(html);
                return Results.File(htmlBytes, "text/html; charset=utf-8",
                    $"SmartFund_Portfolio_{portfolioId.ToString("N")[..8]}_{DateTime.UtcNow:yyyyMMdd}.html");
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
