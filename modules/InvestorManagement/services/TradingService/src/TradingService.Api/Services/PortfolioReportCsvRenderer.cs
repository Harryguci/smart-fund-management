using System.Globalization;
using System.Text;

namespace TradingService.Api.Services;

public static class PortfolioReportCsvRenderer
{
    public static byte[] Render(PortfolioReportData data)
    {
        var sb = new StringBuilder();
        sb.Append('\uFEFF'); // BOM for Excel UTF-8
        sb.AppendLine("Symbol,Asset Class,Quantity,Avg Cost,Last Price,Market Value,Weight %,Unrealized P&L,Stale");

        foreach (var h in data.Holdings)
        {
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
                h.IsStale ? "Yes" : "No"));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}