using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TradingService.Api.Services;

public static class PortfolioReportPdfRenderer
{
    public static byte[] Render(PortfolioReportData data)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                page.Header().Element(c => ComposeHeader(c, data));
                page.Content().Element(c => ComposeContent(c, data));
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

    private static void ComposeHeader(IContainer container, PortfolioReportData data)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text("SmartFund").FontSize(20).Bold().FontColor(Colors.Blue.Darken3);
                    c.Item().Text("Portfolio Performance Report").FontSize(14).SemiBold().FontColor(Colors.Grey.Darken2);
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

                table.Cell().Text("Portfolio:").SemiBold();
                table.Cell().Text(data.PortfolioName);
                table.Cell().Text("Fund:").SemiBold();
                table.Cell().Text(data.FundId ?? "N/A");
                table.Cell().Text("As Of:").SemiBold();
                table.Cell().Text(data.AsOf.ToString("yyyy-MM-dd HH:mm:ss") + " UTC");
                table.Cell().Text("Positions:").SemiBold();
                table.Cell().Text(data.PositionCount.ToString());
            });
        });
    }

    private static void ComposeContent(IContainer container, PortfolioReportData data)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // KPI Cards
            var totalPnL = data.TotalValue - data.TotalCost;
            var pnLColor = totalPnL >= 0 ? Colors.Green.Darken2 : Colors.Red.Darken2;

            column.Item().Row(row =>
            {
                row.RelativeItem().Background(Colors.Blue.Lighten5).Padding(10).Column(kpi =>
                {
                    kpi.Item().Text("Total Market Value").FontSize(8).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(data.TotalValue.ToString("N2", CultureInfo.InvariantCulture)).FontSize(14).Bold();
                });
                row.RelativeItem().Background(Colors.Green.Lighten5).Padding(10).Column(kpi =>
                {
                    kpi.Item().Text("Unrealized P&L").FontSize(8).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(totalPnL.ToString("N2", CultureInfo.InvariantCulture)).FontSize(14).Bold().FontColor(pnLColor);
                });
            });

            column.Item().PaddingTop(8).Row(row =>
            {
                row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(kpi =>
                {
                    kpi.Item().Text("Total Cost Basis").FontSize(8).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(data.TotalCost.ToString("N2", CultureInfo.InvariantCulture)).FontSize(12).Bold();
                });
                row.RelativeItem().Background(data.StaleQuoteCount > 0 ? Colors.Orange.Lighten4 : Colors.Grey.Lighten4).Padding(10).Column(kpi =>
                {
                    kpi.Item().Text("Stale Quotes").FontSize(8).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(data.StaleQuoteCount.ToString()).FontSize(12).Bold();
                });
            });

            // Holdings table
            column.Item().PaddingTop(16).Text("Holdings").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);

            column.Item().PaddingTop(6).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.8f); // Symbol
                    columns.RelativeColumn(1.2f);  // Class
                    columns.RelativeColumn(1.2f);  // Qty
                    columns.RelativeColumn(1.5f);  // Avg Cost
                    columns.RelativeColumn(1.5f);  // Last Price
                    columns.RelativeColumn(2);     // Mkt Value
                    columns.RelativeColumn(1.2f);  // Weight %
                    columns.RelativeColumn(1.5f);  // Unrealized
                });

                var headerBg = Colors.Blue.Darken2;
                table.Header(header =>
                {
                    header.Cell().Background(headerBg).Padding(3).Text("Symbol").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).Text("Class").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Qty").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Avg Cost").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Last Price").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Mkt Value").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Weight %").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Unreal P&L").FontColor(Colors.White).Bold().FontSize(7);
                });

                bool alternate = false;
                foreach (var h in data.Holdings)
                {
                    var rowBg = alternate ? Colors.Grey.Lighten4 : Colors.White;
                    alternate = !alternate;

                    table.Cell().Background(rowBg).Padding(2).Text(h.Symbol).FontSize(7);
                    if (h.IsStale)
                        table.Cell().Background(rowBg).Padding(2).Text(h.AssetClass + " *").FontSize(7).FontColor(Colors.Orange.Darken2);
                    else
                        table.Cell().Background(rowBg).Padding(2).Text(h.AssetClass).FontSize(7);

                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.Quantity.ToString("N0", CultureInfo.InvariantCulture)).FontSize(7);
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.AvgCost.ToString("N6", CultureInfo.InvariantCulture)).FontSize(7);
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.LastPrice.ToString("N6", CultureInfo.InvariantCulture)).FontSize(7);
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.MarketValue.ToString("N2", CultureInfo.InvariantCulture)).FontSize(7);
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.Weight.ToString("F2", CultureInfo.InvariantCulture) + "%").FontSize(7);

                    var pnlColor = h.UnrealizedPnL >= 0 ? Colors.Green.Darken2 : Colors.Red.Darken2;
                    table.Cell().Background(rowBg).Padding(2).AlignRight()
                        .Text((h.UnrealizedPnL?.ToString("N2", CultureInfo.InvariantCulture) ?? "—")).FontSize(7).FontColor(pnlColor);
                }
            });

            column.Item().PaddingTop(12).BorderTop(1).BorderColor(Colors.Grey.Lighten2)
                .Text("This report is generated by SmartFund Management System. * Stale quotes may affect valuation accuracy.")
                .FontSize(7).Italic().FontColor(Colors.Grey.Medium);
        });
    }
}