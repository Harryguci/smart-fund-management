using System.Globalization;
using System.Text;

namespace TradingService.Api.Services;

public static class PortfolioReportCsvRenderer
{
    public static byte[] Render(PortfolioReportData data)
    {
        var sb = new StringBuilder();
        sb.Append('\uFEFF'); // BOM for Excel UTF-8

        // --- Holdings Section ---
        sb.AppendLine("=== HOLDINGS ===");
        sb.AppendLine("Symbol,Asset Class,Quantity,Avg Cost,Last Price,Market Value,Weight %,Unrealized P&L,Return %,Stale");

        foreach (var h in data.Holdings)
        {
            var ret = h.UnrealizedPnL.HasValue && h.CostBasis != 0
                ? ((h.UnrealizedPnL.Value / h.CostBasis) * 100m).ToString("F2", CultureInfo.InvariantCulture)
                : "";
            var avgCost = h.AvgCost.ToString("F6", CultureInfo.InvariantCulture);
            var unrealized = h.UnrealizedPnL?.ToString("F2", CultureInfo.InvariantCulture) ?? "";
            sb.AppendLine(string.Join(",",
                h.Symbol,
                h.AssetClass,
                h.Quantity.ToString(CultureInfo.InvariantCulture),
                avgCost,
                h.LastPrice.ToString("F6", CultureInfo.InvariantCulture),
                h.MarketValue.ToString("F2", CultureInfo.InvariantCulture),
                h.Weight.ToString("F2", CultureInfo.InvariantCulture),
                unrealized,
                ret,
                h.IsStale ? "Yes" : "No"));
        }

        // --- Allocation Section ---
        if (data.Allocations.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("=== ASSET ALLOCATION ===");
            sb.AppendLine("Asset Class,Market Value,Weight %");
            foreach (var a in data.Allocations)
            {
                sb.AppendLine(string.Join(",",
                    a.AssetClass,
                    a.MarketValue.ToString("F2", CultureInfo.InvariantCulture),
                    a.Weight.ToString("F2", CultureInfo.InvariantCulture)));
            }
        }

        // --- Transactions Section ---
        if (data.Transactions.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("=== TRANSACTIONS ===");
            sb.AppendLine("Date,Symbol,Side,Shares,Price,Net Value,Rationale");
            foreach (var t in data.Transactions)
            {
                sb.AppendLine(string.Join(",",
                    t.Date.ToString("yyyy-MM-dd"),
                    t.Symbol,
                    t.Side,
                    t.Shares.ToString(CultureInfo.InvariantCulture),
                    t.Price.ToString("F6", CultureInfo.InvariantCulture),
                    t.NetValue.ToString("F2", CultureInfo.InvariantCulture),
                    EscapeCsv(t.Rationale)));
            }
        }

        if (data.MoneyFlows.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("=== MONEY FLOWS ===");
            sb.AppendLine("Date,Type,Direction,Amount,Currency,Description,System Generated");
            foreach (var flow in data.MoneyFlows)
            {
                sb.AppendLine(string.Join(",",
                    flow.Date.ToString("yyyy-MM-dd"),
                    flow.EntryType,
                    flow.Direction,
                    flow.Amount.ToString("F2", CultureInfo.InvariantCulture),
                    flow.Currency,
                    EscapeCsv(flow.Description),
                    flow.IsSystemGenerated ? "Yes" : "No"));
            }
        }

        // --- Summary footer ---
        sb.AppendLine();
        sb.AppendLine("=== SUMMARY ===");
        sb.AppendLine($"Portfolio,{EscapeCsv(data.PortfolioName)}");
        sb.AppendLine($"Fund,{data.FundId ?? "N/A"}");
        sb.AppendLine($"Period,{EscapeCsv(data.PeriodLabel)}");
        sb.AppendLine($"As Of,{data.AsOf:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"Total Value,{data.TotalValue.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Total Cost,{data.TotalCost.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Unrealized P&L,{(data.TotalValue - data.TotalCost).ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Buy Count,{data.BuyCount}");
        sb.AppendLine($"Sell Count,{data.SellCount}");
        sb.AppendLine($"Buy Total,{data.BuyTotalValue.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Sell Total,{data.SellTotalValue.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Manual In Total,{data.ManualInTotal.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Manual Out Total,{data.ManualOutTotal.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Net Money Flow,{data.NetMoneyFlow.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Opening Cash Balance,{data.OpeningCashBalance.ToString("F2", CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Closing Cash Balance,{data.ClosingCashBalance.ToString("F2", CultureInfo.InvariantCulture)}");

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string EscapeCsv(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Contains(',') || s.Contains('"') || s.Contains('\n')
            ? $"\"{s.Replace("\"", "\"\"")}\""
            : s;
    }
}
