using System.Globalization;
using FundBalanceService.Api.Contracts;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FundBalanceService.Api.Services;

public static class NavExportPdfRenderer
{
    public static byte[] Render(
        string fundId,
        string fundName,
        DateTime? fromDate,
        DateTime? toDate,
        IReadOnlyList<NavHistoryEntryDto> history)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("DejaVu Sans"));

                // --- Header ---
                page.Header().Element(c => ComposeHeader(c, fundId, fundName, fromDate, toDate, history));

                // --- Content ---
                page.Content().Element(c => ComposeContent(c, history));

                // --- Footer ---
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("SmartFund Hệ thống quản lý quỹ - ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                    text.Span($" - Tạo lúc {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void ComposeHeader(
        IContainer container,
        string fundId,
        string fundName,
        DateTime? fromDate,
        DateTime? toDate,
        IReadOnlyList<NavHistoryEntryDto> history)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text("SmartFund").FontSize(20).Bold().FontColor(Colors.Blue.Darken3);
                    c.Item().Text("Báo cáo tính NAV").FontSize(14).SemiBold().FontColor(Colors.Grey.Darken2);
                });
            });

            column.Item().PaddingVertical(10).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);

            column.Item().PaddingTop(8).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                });

                table.Cell().Text("Quỹ:").SemiBold();
                table.Cell().Text($"{fundName} ({fundId})");

                if (fromDate.HasValue || toDate.HasValue)
                {
                    table.Cell().Text("Khoảng thời gian:").SemiBold();
                    table.Cell().Text($"{(fromDate.HasValue ? fromDate.Value.ToString("yyyy-MM-dd") : "Sớm nhất")} đến {(toDate.HasValue ? toDate.Value.ToString("yyyy-MM-dd") : "Mới nhất")}");
                }

                table.Cell().Text("Số bản ghi:").SemiBold();
                table.Cell().Text(history.Count.ToString());
            });
        });
    }

    private static void ComposeContent(IContainer container, IReadOnlyList<NavHistoryEntryDto> history)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // Khung tóm tắt
            if (history.Count > 0)
            {
                var latest = history[0];
                var oldest = history[^1];

                column.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(summary =>
                {
                    summary.Item().Text("Tóm tắt").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);
                    summary.Item().PaddingTop(6).Table(summaryTable =>
                    {
                        summaryTable.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.RelativeColumn(2);
                            c.RelativeColumn(3);
                            c.RelativeColumn(2);
                        });

                        // Hàng 1
                        summaryTable.Cell().Text("Ngày NAV gần nhất:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.CalculationDate.ToString("yyyy-MM-dd")).FontSize(9);
                        summaryTable.Cell().Text("NAV/cổ phần gần nhất:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.NavPerShare.ToString("N6", CultureInfo.InvariantCulture)).FontSize(9);

                        // Hàng 2
                        summaryTable.Cell().Text("Cao nhất trong kỳ:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(history.Max(h => h.NavPerShare).ToString("N6", CultureInfo.InvariantCulture)).FontSize(9);
                        summaryTable.Cell().Text("Thấp nhất trong kỳ:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(history.Min(h => h.NavPerShare).ToString("N6", CultureInfo.InvariantCulture)).FontSize(9);

                        // Hàng 3
                        summaryTable.Cell().Text("Tổng tài sản gần nhất:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.TotalAssets.ToString("N2", CultureInfo.InvariantCulture)).FontSize(9);
                        summaryTable.Cell().Text("Số cổ phần lưu hành gần nhất:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.OutstandingShares.ToString("N0", CultureInfo.InvariantCulture)).FontSize(9);
                    });
                });
            }

            // Bảng lịch sử
            column.Item().PaddingTop(14).Text("Lịch sử tính NAV").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);

            column.Item().PaddingTop(6).Table(table =>
            {
                // Định nghĩa cột
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);  // Ngày
                    columns.RelativeColumn(1.5f); // Trạng thái
                    columns.RelativeColumn(3);  // Tổng tài sản
                    columns.RelativeColumn(2.5f); // Tổng nợ phải trả
                    columns.RelativeColumn(2);  // Cổ phần
                    columns.RelativeColumn(2);  // NAV/cổ phần
                });

                // Hàng tiêu đề
                var headerBg = Colors.Blue.Darken2;
                var headerFg = Colors.White;

                table.Header(header =>
                {
                    header.Cell().Background(headerBg).Padding(4).Text("Ngày").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).Text("Trạng thái").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("Tổng tài sản").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("Tổng nợ phải trả").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("Cổ phần").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("NAV/cổ phần").FontColor(headerFg).Bold().FontSize(8);
                });

                // Dòng dữ liệu (cũ nhất trước)
                bool alternate = false;
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    var entry = history[i];
                    var rowBg = alternate ? Colors.Grey.Lighten4 : Colors.White;
                    alternate = !alternate;

                    table.Cell().Background(rowBg).Padding(3).Text(entry.CalculationDate.ToString("yyyy-MM-dd")).FontSize(8);
                    table.Cell().Background(rowBg).Padding(3).Text(entry.Status).FontSize(8);

                    table.Cell().Background(rowBg).Padding(3).AlignRight()
                        .Text(entry.TotalAssets.ToString("N2", CultureInfo.InvariantCulture)).FontSize(8);

                    table.Cell().Background(rowBg).Padding(3).AlignRight()
                        .Text(entry.TotalLiabilities.ToString("N2", CultureInfo.InvariantCulture)).FontSize(8);

                    table.Cell().Background(rowBg).Padding(3).AlignRight()
                        .Text(entry.OutstandingShares.ToString("N0", CultureInfo.InvariantCulture)).FontSize(8);

                    var navColor = entry.NavPerShare >= 0 ? Colors.Black : Colors.Red.Medium;
                    table.Cell().Background(rowBg).Padding(3).AlignRight()
                        .Text(entry.NavPerShare.ToString("N6", CultureInfo.InvariantCulture)).FontSize(8).FontColor(navColor);
                }
            });

            // Lưu ý miễn trừ
            column.Item().PaddingTop(16).BorderTop(1).BorderColor(Colors.Grey.Lighten2)
                .Text("Báo cáo này được tạo bởi Hệ thống quản lý quỹ SmartFund và chỉ dùng cho mục đích nội bộ.")
                .FontSize(7).Italic().FontColor(Colors.Grey.Medium);
        });
    }
}
