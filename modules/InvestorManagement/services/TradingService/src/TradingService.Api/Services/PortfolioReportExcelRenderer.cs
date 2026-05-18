using System.Globalization;
using ClosedXML.Excel;

namespace TradingService.Api.Services;

public static class PortfolioReportExcelRenderer
{
    public static byte[] Render(PortfolioReportData data)
    {
        using var wb = new XLWorkbook();

        // ==================== Summary sheet ====================
        var wsSummary = wb.Worksheets.Add("Summary");
        var totalPnL = data.TotalValue - data.TotalCost;
        var returnPct = data.TotalCost > 0 ? (totalPnL / data.TotalCost) * 100m : 0m;

        wsSummary.Cell(1, 1).Value = "SmartFund Fund Investment Performance & Portfolio Report";
        wsSummary.Cell(1, 1).Style.Font.Bold = true;
        wsSummary.Cell(1, 1).Style.Font.FontSize = 16;

        wsSummary.Cell(2, 1).Value = $"Portfolio: {data.PortfolioName}";
        wsSummary.Cell(3, 1).Value = $"Fund: {data.FundId ?? "N/A"}";
        wsSummary.Cell(4, 1).Value = $"Period: {data.PeriodLabel}";
        wsSummary.Cell(5, 1).Value = $"Generated: {data.AsOf:yyyy-MM-dd HH:mm:ss} UTC";
        wsSummary.Cell(6, 1).Value = $"Currency: {data.Currency}";

        wsSummary.Cell(8, 1).Value = "Total Market Value";
        wsSummary.Cell(8, 2).Value = data.TotalValue;
        wsSummary.Cell(8, 2).Style.NumberFormat.Format = "#,##0.00";

        wsSummary.Cell(9, 1).Value = "Total Cost Basis";
        wsSummary.Cell(9, 2).Value = data.TotalCost;
        wsSummary.Cell(9, 2).Style.NumberFormat.Format = "#,##0.00";

        wsSummary.Cell(10, 1).Value = "Unrealized P&L";
        wsSummary.Cell(10, 2).Value = totalPnL;
        wsSummary.Cell(10, 2).Style.NumberFormat.Format = "+#,##0.00;-#,##0.00";

        wsSummary.Cell(11, 1).Value = "Return %";
        wsSummary.Cell(11, 2).Value = returnPct;
        wsSummary.Cell(11, 2).Style.NumberFormat.Format = "0.00\"%\"";

        wsSummary.Cell(12, 1).Value = "Fund Return (period)";
        wsSummary.Cell(12, 2).Value = data.FundReturnPct;
        wsSummary.Cell(12, 2).Style.NumberFormat.Format = "0.00\"%\"";

        wsSummary.Cell(13, 1).Value = $"{data.BenchmarkName} Return";
        wsSummary.Cell(13, 2).Value = data.BenchmarkReturnPct;
        wsSummary.Cell(13, 2).Style.NumberFormat.Format = "0.00\"%\"";

        wsSummary.Cell(14, 1).Value = "Position Count";
        wsSummary.Cell(14, 2).Value = data.PositionCount;

        wsSummary.Cell(15, 1).Value = "Stale Quotes";
        wsSummary.Cell(15, 2).Value = data.StaleQuoteCount;

        wsSummary.Cell(17, 1).Value = "Opening Cash Balance";
        wsSummary.Cell(17, 2).Value = data.OpeningCashBalance;
        wsSummary.Cell(17, 2).Style.NumberFormat.Format = "#,##0.00";

        wsSummary.Cell(18, 1).Value = "Closing Cash Balance";
        wsSummary.Cell(18, 2).Value = data.ClosingCashBalance;
        wsSummary.Cell(18, 2).Style.NumberFormat.Format = "#,##0.00";

        wsSummary.Cell(19, 1).Value = "Net Money Flow";
        wsSummary.Cell(19, 2).Value = data.NetMoneyFlow;
        wsSummary.Cell(19, 2).Style.NumberFormat.Format = "+#,##0.00;-#,##0.00";

        wsSummary.Column(1).Width = 30;
        wsSummary.Column(2).Width = 20;

        // ==================== Allocation sheet ====================
        if (data.Allocations.Count > 0)
        {
            var wsAlloc = wb.Worksheets.Add("Allocation");
            wsAlloc.Cell(1, 1).Value = "Asset Class";
            wsAlloc.Cell(1, 2).Value = "Market Value";
            wsAlloc.Cell(1, 3).Value = "Weight %";
            FormatHeaderRow(wsAlloc, 1, 3);

            for (int i = 0; i < data.Allocations.Count; i++)
            {
                var a = data.Allocations[i];
                var row = i + 2;
                wsAlloc.Cell(row, 1).Value = a.AssetClass;
                wsAlloc.Cell(row, 2).Value = a.MarketValue;
                wsAlloc.Cell(row, 2).Style.NumberFormat.Format = "#,##0.00";
                wsAlloc.Cell(row, 3).Value = a.Weight;
                wsAlloc.Cell(row, 3).Style.NumberFormat.Format = "0.00\"%\"";
            }

            var totalRow = data.Allocations.Count + 2;
            wsAlloc.Cell(totalRow, 1).Value = "TOTAL";
            wsAlloc.Cell(totalRow, 1).Style.Font.Bold = true;
            wsAlloc.Cell(totalRow, 2).Value = data.TotalValue;
            wsAlloc.Cell(totalRow, 2).Style.NumberFormat.Format = "#,##0.00";
            wsAlloc.Cell(totalRow, 2).Style.Font.Bold = true;
            wsAlloc.Cell(totalRow, 3).Value = 100;
            wsAlloc.Cell(totalRow, 3).Style.NumberFormat.Format = "0.00\"%\"";
            wsAlloc.Cell(totalRow, 3).Style.Font.Bold = true;

            wsAlloc.Columns().AdjustToContents();
        }

        if (data.MoneyFlows.Count > 0)
        {
            var wsFlows = wb.Worksheets.Add("Money Flows");
            wsFlows.Cell(1, 1).Value = "Date";
            wsFlows.Cell(1, 2).Value = "Type";
            wsFlows.Cell(1, 3).Value = "Direction";
            wsFlows.Cell(1, 4).Value = "Amount";
            wsFlows.Cell(1, 5).Value = "Currency";
            wsFlows.Cell(1, 6).Value = "Description";
            wsFlows.Cell(1, 7).Value = "System Generated";
            FormatHeaderRow(wsFlows, 1, 7);

            for (int i = 0; i < data.MoneyFlows.Count; i++)
            {
                var flow = data.MoneyFlows[i];
                var row = i + 2;
                wsFlows.Cell(row, 1).Value = flow.Date.ToString("yyyy-MM-dd");
                wsFlows.Cell(row, 2).Value = flow.EntryType;
                wsFlows.Cell(row, 3).Value = flow.Direction;
                wsFlows.Cell(row, 4).Value = flow.Amount;
                wsFlows.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
                wsFlows.Cell(row, 5).Value = flow.Currency;
                wsFlows.Cell(row, 6).Value = flow.Description;
                wsFlows.Cell(row, 7).Value = flow.IsSystemGenerated ? "Yes" : "No";
            }

            wsFlows.Columns().AdjustToContents();
        }

        // ==================== Holdings sheet ====================
        var ws = wb.Worksheets.Add("Holdings");
        var headers = new[] { "Symbol", "Asset Class", "Quantity", "Avg Cost", "Last Price", "Market Value", "Weight %", "Unrealized P&L", "Return %", "Stale" };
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
            var ret = h.UnrealizedPnL.HasValue && h.CostBasis != 0
                ? (h.UnrealizedPnL.Value / h.CostBasis) * 100m : 0m;

            ws.Cell(row, 1).Value = h.Symbol;
            ws.Cell(row, 2).Value = h.AssetClass;
            ws.Cell(row, 3).Value = h.Quantity;
            ws.Cell(row, 4).Value = h.AvgCost;
            ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.000000";
            ws.Cell(row, 5).Value = h.LastPrice > 0 ? h.LastPrice : (double?)null;
            ws.Cell(row, 5).Style.NumberFormat.Format = "#,##0.000000";
            ws.Cell(row, 6).Value = h.MarketValue;
            ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 7).Value = h.Weight;
            ws.Cell(row, 7).Style.NumberFormat.Format = "0.00\"%\"";
            ws.Cell(row, 8).Value = h.UnrealizedPnL ?? 0;
            ws.Cell(row, 8).Style.NumberFormat.Format = "+#,##0.00;-#,##0.00";
            ws.Cell(row, 9).Value = ret;
            ws.Cell(row, 9).Style.NumberFormat.Format = "0.00\"%\"";
            ws.Cell(row, 10).Value = h.IsStale ? "Yes" : "No";
        }

        ws.Columns().AdjustToContents();

        // ==================== Transactions sheet ====================
        if (data.Transactions.Count > 0)
        {
            var wsTxn = wb.Worksheets.Add("Transactions");

            // Transaction summary
            wsTxn.Cell(1, 1).Value = "Transaction Summary";
            wsTxn.Cell(1, 1).Style.Font.Bold = true;
            wsTxn.Cell(1, 1).Style.Font.FontSize = 13;
            wsTxn.Cell(2, 1).Value = "Buy / Add Trades";
            wsTxn.Cell(2, 2).Value = data.BuyCount;
            wsTxn.Cell(2, 3).Value = data.BuyTotalValue;
            wsTxn.Cell(2, 3).Style.NumberFormat.Format = "#,##0.00";
            wsTxn.Cell(3, 1).Value = "Sell / Trim Trades";
            wsTxn.Cell(3, 2).Value = data.SellCount;
            wsTxn.Cell(3, 3).Value = data.SellTotalValue;
            wsTxn.Cell(3, 3).Style.NumberFormat.Format = "#,##0.00";
            wsTxn.Cell(4, 1).Value = "Net Flow";
            wsTxn.Cell(4, 2).Value = data.BuyTotalValue - data.SellTotalValue;
            wsTxn.Cell(4, 2).Style.NumberFormat.Format = "+#,##0.00;-#,##0.00";
            wsTxn.Cell(5, 1).Value = "Realized P&L";
            wsTxn.Cell(5, 2).Value = data.RealizedPnL;
            wsTxn.Cell(5, 2).Style.NumberFormat.Format = "+#,##0.00;-#,##0.00";

            // Transaction detail table
            wsTxn.Cell(7, 1).Value = "Date";
            wsTxn.Cell(7, 2).Value = "Symbol";
            wsTxn.Cell(7, 3).Value = "Side";
            wsTxn.Cell(7, 4).Value = "Shares";
            wsTxn.Cell(7, 5).Value = "Price";
            wsTxn.Cell(7, 6).Value = "Net Value";
            wsTxn.Cell(7, 7).Value = "Rationale";
            FormatHeaderRow(wsTxn, 7, 7);

            for (int i = 0; i < data.Transactions.Count; i++)
            {
                var t = data.Transactions[i];
                var row = i + 8;
                wsTxn.Cell(row, 1).Value = t.Date.ToString("yyyy-MM-dd");
                wsTxn.Cell(row, 2).Value = t.Symbol;
                wsTxn.Cell(row, 3).Value = t.Side;
                wsTxn.Cell(row, 4).Value = t.Shares;
                wsTxn.Cell(row, 5).Value = t.Price;
                wsTxn.Cell(row, 5).Style.NumberFormat.Format = "#,##0.000000";
                wsTxn.Cell(row, 6).Value = t.NetValue;
                wsTxn.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                wsTxn.Cell(row, 7).Value = t.Rationale;
            }

            wsTxn.Columns().AdjustToContents();
        }

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }

    private static void FormatHeaderRow(IXLWorksheet ws, int row, int colCount)
    {
        for (int c = 1; c <= colCount; c++)
        {
            var cell = ws.Cell(row, c);
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(0x1D4ED8);
            cell.Style.Font.FontColor = XLColor.White;
        }
    }
}
