using System.Globalization;
using ClosedXML.Excel;
using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Services;

public static class NavExportExcelRenderer
{
    public static byte[] Render(string fundId, string fundName, IReadOnlyList<NavHistoryEntryDto> history)
    {
        using var workbook = new XLWorkbook();

        // -- Trang tổng quan --
        var wsSummary = workbook.Worksheets.Add("Tổng quan");
        wsSummary.Cell(1, 1).Value = "Báo cáo NAV SmartFund";
        wsSummary.Cell(1, 1).Style.Font.Bold = true;
        wsSummary.Cell(1, 1).Style.Font.FontSize = 16;

        wsSummary.Cell(2, 1).Value = $"Quỹ: {fundName} ({fundId})";
        wsSummary.Cell(3, 1).Value = $"Được tạo lúc: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC";
        wsSummary.Cell(4, 1).Value = $"Số bản ghi: {history.Count}";
        wsSummary.Cell(5, 1).Value = history.Count > 0
            ? $"Khoảng thời gian: {history[^1].CalculationDate:yyyy-MM-dd} đến {history[0].CalculationDate:yyyy-MM-dd}"
            : "Khoảng thời gian: Không áp dụng";

        // Tóm tắt NAV gần nhất
        if (history.Count > 0)
        {
            var latest = history[0];
            wsSummary.Cell(7, 1).Value = "NAV gần nhất";
            wsSummary.Cell(7, 1).Style.Font.Bold = true;
            wsSummary.Cell(8, 1).Value = "Ngày";
            wsSummary.Cell(8, 2).Value = latest.CalculationDate.ToString("yyyy-MM-dd");
            wsSummary.Cell(9, 1).Value = "NAV trên mỗi cổ phần";
            wsSummary.Cell(9, 2).Value = latest.NavPerShare;
            wsSummary.Cell(9, 2).Style.NumberFormat.Format = "#,##0.000000";
            wsSummary.Cell(10, 1).Value = "Tổng tài sản";
            wsSummary.Cell(10, 2).Value = latest.TotalAssets;
            wsSummary.Cell(10, 2).Style.NumberFormat.Format = "#,##0.00";
            wsSummary.Cell(11, 1).Value = "Tổng nợ phải trả";
            wsSummary.Cell(11, 2).Value = latest.TotalLiabilities;
            wsSummary.Cell(11, 2).Style.NumberFormat.Format = "#,##0.00";
            wsSummary.Cell(12, 1).Value = "Cổ phần lưu hành";
            wsSummary.Cell(12, 2).Value = latest.OutstandingShares;
            wsSummary.Cell(12, 2).Style.NumberFormat.Format = "#,##0";
        }

        wsSummary.Column(1).Width = 25;
        wsSummary.Column(2).Width = 20;

        // -- Trang lịch sử --
        var ws = workbook.Worksheets.Add("Lịch sử NAV");

        // Tiêu đề cột
        var headers = new[] { "Ngày", "Trạng thái", "Tổng tài sản", "Tổng nợ phải trả", "Cổ phần lưu hành", "NAV trên mỗi cổ phần" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(0x1D4ED8);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        // Dòng dữ liệu (lịch sử đang ở thứ tự mới nhất trước; đổi sang cũ nhất trước)
        for (int j = 0; j < history.Count; j++)
        {
            var entry = history[history.Count - 1 - j]; // cũ nhất trước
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

        // Tự động căn độ rộng cột
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
