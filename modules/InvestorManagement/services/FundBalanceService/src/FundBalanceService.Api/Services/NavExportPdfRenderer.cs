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
                    text.Span("SmartFund Management System — ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                    text.Span($" — Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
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
                    c.Item().Text("NAV Calculation Report").FontSize(14).SemiBold().FontColor(Colors.Grey.Darken2);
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

                table.Cell().Text("Fund:").SemiBold();
                table.Cell().Text($"{fundName} ({fundId})");

                if (fromDate.HasValue || toDate.HasValue)
                {
                    table.Cell().Text("Period:").SemiBold();
                    table.Cell().Text($"{(fromDate.HasValue ? fromDate.Value.ToString("yyyy-MM-dd") : "Earliest")} to {(toDate.HasValue ? toDate.Value.ToString("yyyy-MM-dd") : "Latest")}");
                }

                table.Cell().Text("Records:").SemiBold();
                table.Cell().Text(history.Count.ToString());
            });
        });
    }

    private static void ComposeContent(IContainer container, IReadOnlyList<NavHistoryEntryDto> history)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // Summary box
            if (history.Count > 0)
            {
                var latest = history[0];
                var oldest = history[^1];

                column.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(summary =>
                {
                    summary.Item().Text("Summary").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);
                    summary.Item().PaddingTop(6).Table(summaryTable =>
                    {
                        summaryTable.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.RelativeColumn(2);
                            c.RelativeColumn(3);
                            c.RelativeColumn(2);
                        });

                        // Row 1
                        summaryTable.Cell().Text("Latest NAV Date:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.CalculationDate.ToString("yyyy-MM-dd")).FontSize(9);
                        summaryTable.Cell().Text("Latest NAV/Share:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.NavPerShare.ToString("N6", CultureInfo.InvariantCulture)).FontSize(9);

                        // Row 2
                        summaryTable.Cell().Text("Period High:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(history.Max(h => h.NavPerShare).ToString("N6", CultureInfo.InvariantCulture)).FontSize(9);
                        summaryTable.Cell().Text("Period Low:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(history.Min(h => h.NavPerShare).ToString("N6", CultureInfo.InvariantCulture)).FontSize(9);

                        // Row 3
                        summaryTable.Cell().Text("Latest Total Assets:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.TotalAssets.ToString("N2", CultureInfo.InvariantCulture)).FontSize(9);
                        summaryTable.Cell().Text("Latest Outstanding Shares:").SemiBold().FontSize(9);
                        summaryTable.Cell().Text(latest.OutstandingShares.ToString("N0", CultureInfo.InvariantCulture)).FontSize(9);
                    });
                });
            }

            // History table
            column.Item().PaddingTop(14).Text("NAV Calculation History").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);

            column.Item().PaddingTop(6).Table(table =>
            {
                // Define columns
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);  // Date
                    columns.RelativeColumn(1.5f); // Status
                    columns.RelativeColumn(3);  // Total Assets
                    columns.RelativeColumn(2.5f); // Total Liabilities
                    columns.RelativeColumn(2);  // Shares
                    columns.RelativeColumn(2);  // NAV/Share
                });

                // Header row
                var headerBg = Colors.Blue.Darken2;
                var headerFg = Colors.White;

                table.Header(header =>
                {
                    header.Cell().Background(headerBg).Padding(4).Text("Date").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).Text("Status").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("Total Assets").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("Total Liabilities").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("Shares").FontColor(headerFg).Bold().FontSize(8);
                    header.Cell().Background(headerBg).Padding(4).AlignRight().Text("NAV/Share").FontColor(headerFg).Bold().FontSize(8);
                });

                // Data rows (oldest first)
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

            // Disclaimer
            column.Item().PaddingTop(16).BorderTop(1).BorderColor(Colors.Grey.Lighten2)
                .Text("This report is generated by SmartFund Management System and is for internal use only.")
                .FontSize(7).Italic().FontColor(Colors.Grey.Medium);
        });
    }
}