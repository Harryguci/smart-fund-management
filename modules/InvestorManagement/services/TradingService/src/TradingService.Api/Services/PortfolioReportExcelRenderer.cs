using System.Globalization;
using ClosedXML.Excel;

namespace TradingService.Api.Services;

public static class PortfolioReportExcelRenderer
{
    public static byte[] Render(PortfolioReportData data)
    {
        using var wb = new XLWorkbook();

        // Summary sheet
        var wsSummary = wb.Worksheets.Add("Summary");
        wsSummary.Cell(1, 1).Value = "SmartFund Portfolio Performance Report";
        wsSummary.Cell(1, 1).Style.Font.Bold = true;
        wsSummary.Cell(1, 1).Style.Font.FontSize = 16;
        wsSummary.Cell(2, 1).Value = $"Portfolio: {data.PortfolioName}";
        wsSummary.Cell(3, 1).Value = $"Fund: {data.FundId ?? "N/A"}";
        wsSummary.Cell(4, 1).Value = $"Generated: {data.AsOf:yyyy-MM-dd HH:mm:ss} UTC";
        wsSummary.Cell(6, 1).Value = "Total Market Value";
        wsSummary.Cell(6, 2).Value = data.TotalValue;
        wsSummary.Cell(6, 2).Style.NumberFormat.Format = "#,##0.00";
        wsSummary.Cell(7, 1).Value = "Total Cost Basis";
        wsSummary.Cell(7, 2).Value = data.TotalCost;
        wsSummary.Cell(7, 2).Style.NumberFormat.Format = "#,##0.00";
        wsSummary.Cell(8, 1).Value = "Unrealized P&L";
        wsSummary.Cell(8, 2).Value = data.TotalValue - data.TotalCost;
        wsSummary.Cell(8, 2).Style.NumberFormat.Format = "+#,##0.00;-#,##0.00";
        wsSummary.Cell(9, 1).Value = "Position Count";
        wsSummary.Cell(9, 2).Value = data.PositionCount;
        wsSummary.Cell(10, 1).Value = "Stale Quotes";
        wsSummary.Cell(10, 2).Value = data.StaleQuoteCount;
        wsSummary.Column(1).Width = 25;
        wsSummary.Column(2).Width = 20;

        // Holdings sheet
        var ws = wb.Worksheets.Add("Holdings");
        var headers = new[] { "Symbol", "Asset Class", "Quantity", "Avg Cost", "Last Price", "Market Value", "Weight %", "Unrealized P&L", "Stale" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(0x1D4ED8);
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (int j = 0; j < data.Holdings.Count; j++)
        {
            var h = data.Holdings[j];
            var row = j + 2;
            ws.Cell(row, 1).Value = h.Symbol;
            ws.Cell(row, 2).Value = h.AssetClass;
            ws.Cell(row, 3).Value = h.Quantity;
            ws.Cell(row, 4).Value = h.AvgCost;
            ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.000000";
            ws.Cell(row, 5).Value = h.LastPrice;
            ws.Cell(row, 5).Style.NumberFormat.Format = "#,##0.000000";
            ws.Cell(row, 6).Value = h.MarketValue;
            ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 7).Value = h.Weight;
            ws.Cell(row, 7).Style.NumberFormat.Format = "0.00";
            ws.Cell(row, 8).Value = h.UnrealizedPnL ?? 0;
            ws.Cell(row, 8).Style.NumberFormat.Format = "+#,##0.00;-#,##0.00";
            ws.Cell(row, 9).Value = h.IsStale ? "Yes" : "No";
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }
}