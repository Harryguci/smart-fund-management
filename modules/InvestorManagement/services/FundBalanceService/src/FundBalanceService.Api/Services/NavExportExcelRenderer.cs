using System.Globalization;
using ClosedXML.Excel;
using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Services;

public static class NavExportExcelRenderer
{
    public static byte[] Render(string fundId, string fundName, IReadOnlyList<NavHistoryEntryDto> history)
    {
        using var workbook = new XLWorkbook();

        // -- Summary sheet --
        var wsSummary = workbook.Worksheets.Add("Summary");
        wsSummary.Cell(1, 1).Value = "SmartFund NAV Report";
        wsSummary.Cell(1, 1).Style.Font.Bold = true;
        wsSummary.Cell(1, 1).Style.Font.FontSize = 16;

        wsSummary.Cell(2, 1).Value = $"Fund: {fundName} ({fundId})";
        wsSummary.Cell(3, 1).Value = $"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC";
        wsSummary.Cell(4, 1).Value = $"Records: {history.Count}";
        wsSummary.Cell(5, 1).Value = history.Count > 0
            ? $"Period: {history[^1].CalculationDate:yyyy-MM-dd} to {history[0].CalculationDate:yyyy-MM-dd}"
            : "Period: N/A";

        // Latest NAV summary
        if (history.Count > 0)
        {
            var latest = history[0];
            wsSummary.Cell(7, 1).Value = "Latest NAV";
            wsSummary.Cell(7, 1).Style.Font.Bold = true;
            wsSummary.Cell(8, 1).Value = "Date";
            wsSummary.Cell(8, 2).Value = latest.CalculationDate.ToString("yyyy-MM-dd");
            wsSummary.Cell(9, 1).Value = "NAV per Share";
            wsSummary.Cell(9, 2).Value = latest.NavPerShare;
            wsSummary.Cell(9, 2).Style.NumberFormat.Format = "#,##0.000000";
            wsSummary.Cell(10, 1).Value = "Total Assets";
            wsSummary.Cell(10, 2).Value = latest.TotalAssets;
            wsSummary.Cell(10, 2).Style.NumberFormat.Format = "#,##0.00";
            wsSummary.Cell(11, 1).Value = "Total Liabilities";
            wsSummary.Cell(11, 2).Value = latest.TotalLiabilities;
            wsSummary.Cell(11, 2).Style.NumberFormat.Format = "#,##0.00";
            wsSummary.Cell(12, 1).Value = "Outstanding Shares";
            wsSummary.Cell(12, 2).Value = latest.OutstandingShares;
            wsSummary.Cell(12, 2).Style.NumberFormat.Format = "#,##0";
        }

        wsSummary.Column(1).Width = 25;
        wsSummary.Column(2).Width = 20;

        // -- History sheet --
        var ws = workbook.Worksheets.Add("NAV History");

        // Headers
        var headers = new[] { "Date", "Status", "Total Assets", "Total Liabilities", "Outstanding Shares", "NAV per Share" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(0x1D4ED8);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        // Data rows (history is in reverse chronological order; put oldest first)
        for (int j = 0; j < history.Count; j++)
        {
            var entry = history[history.Count - 1 - j]; // oldest first
            var row = j + 2;

            ws.Cell(row, 1).Value = entry.CalculationDate.ToString("yyyy-MM-dd");
            ws.Cell(row, 2).Value = entry.Status;
            ws.Cell(row, 3).Value = entry.TotalAssets;
            ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 4).Value = entry.TotalLiabilities;
            ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 5).Value = entry.OutstandingShares;
            ws.Cell(row, 5).Style.NumberFormat.Format = "#,##0";
            ws.Cell(row, 6).Value = entry.NavPerShare;
            ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0.000000";
        }

        // Auto-fit columns
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}