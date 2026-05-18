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
                    c.Item().Text("Fund Investment Performance & Portfolio Report").FontSize(14).SemiBold().FontColor(Colors.Grey.Darken2);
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

                table.Cell().Text("Fund / Portfolio:").SemiBold();
                table.Cell().Text($"{data.FundName ?? data.PortfolioName} ({data.FundId})");
                table.Cell().Text("Period:").SemiBold();
                table.Cell().Text(data.PeriodLabel);
                table.Cell().Text("As Of:").SemiBold();
                table.Cell().Text(data.AsOf.ToString("yyyy-MM-dd HH:mm:ss") + " UTC");
                table.Cell().Text("Currency:").SemiBold();
                table.Cell().Text(data.Currency);
                table.Cell().Text("Positions:").SemiBold();
                table.Cell().Text(data.PositionCount.ToString());
            });
        });
    }

    private static void ComposeContent(IContainer container, PortfolioReportData data)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // KPI Cards row 1
            var totalPnL = data.TotalValue - data.TotalCost;
            var returnPct = data.TotalCost > 0 ? (totalPnL / data.TotalCost) * 100m : 0m;
            var pnLColor = totalPnL >= 0 ? Colors.Green.Darken2 : Colors.Red.Darken2;

            column.Item().Row(row =>
            {
                row.RelativeItem().Background(Colors.Blue.Lighten5).Padding(8).Column(kpi =>
                {
                    kpi.Item().Text("Total Market Value").FontSize(7).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(FormatCurrency(data.TotalValue, data.Currency)).FontSize(12).Bold();
                });
                row.RelativeItem().Background(totalPnL >= 0 ? Colors.Green.Lighten5 : Colors.Red.Lighten5).Padding(8).Column(kpi =>
                {
                    kpi.Item().Text("Unrealized P&L").FontSize(7).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text($"{(totalPnL >= 0 ? "+" : "")}{FormatCurrency(totalPnL, data.Currency)} ({(returnPct >= 0 ? "+" : "")}{returnPct:F2}%)").FontSize(12).Bold().FontColor(pnLColor);
                });
            });

            column.Item().PaddingTop(4).Row(row =>
            {
                row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(8).Column(kpi =>
                {
                    kpi.Item().Text("Total Cost Basis").FontSize(7).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(FormatCurrency(data.TotalCost, data.Currency)).FontSize(11).Bold();
                });
                row.RelativeItem().Background(data.StaleQuoteCount > 0 ? Colors.Orange.Lighten4 : Colors.Grey.Lighten4).Padding(8).Column(kpi =>
                {
                    kpi.Item().Text("Fund Return / Benchmark").FontSize(7).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text($"{(data.FundReturnPct >= 0 ? "+" : "")}{data.FundReturnPct:F2}% vs {(data.BenchmarkReturnPct >= 0 ? "+" : "")}{data.BenchmarkReturnPct:F2}% ({data.BenchmarkName})").FontSize(11).Bold();
                });
            });

            // Asset Allocation section
            if (data.Allocations.Count > 0)
            {
                column.Item().PaddingTop(16).Text("Asset Allocation").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);
                column.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1.5f);
                    });
                    var headerBg = Colors.Blue.Darken2;
                    table.Header(header =>
                    {
                        header.Cell().Background(headerBg).Padding(3).Text("Asset Class").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Market Value").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Weight").FontColor(Colors.White).Bold().FontSize(7);
                    });
                    bool alt = false;
                    foreach (var a in data.Allocations)
                    {
                        var bg = alt ? Colors.Grey.Lighten4 : Colors.White; alt = !alt;
                        table.Cell().Background(bg).Padding(3).Text(a.AssetClass).FontSize(8);
                        table.Cell().Background(bg).Padding(3).AlignRight().Text(FormatCurrency(a.MarketValue, data.Currency)).FontSize(8);
                        table.Cell().Background(bg).Padding(3).AlignRight().Text($"{a.Weight:F2}%").FontSize(8);
                    }
                    table.Cell().Background(Colors.Blue.Darken2).Padding(3).Text("TOTAL").FontColor(Colors.White).Bold().FontSize(7);
                    table.Cell().Background(Colors.Blue.Darken2).Padding(3).AlignRight().Text(FormatCurrency(data.TotalValue, data.Currency)).FontColor(Colors.White).Bold().FontSize(7);
                    table.Cell().Background(Colors.Blue.Darken2).Padding(3).AlignRight().Text("100%").FontColor(Colors.White).Bold().FontSize(7);
                });
            }

            // Holdings table
            column.Item().PaddingTop(16).Text("Holdings").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);

            column.Item().PaddingTop(6).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.6f); // Symbol
                    columns.RelativeColumn(1f);   // Class
                    columns.RelativeColumn(1.2f); // Qty
                    columns.RelativeColumn(1.4f); // Avg Cost
                    columns.RelativeColumn(1.4f); // Last Price
                    columns.RelativeColumn(1.8f); // Mkt Value
                    columns.RelativeColumn(1.2f); // Weight %
                    columns.RelativeColumn(1.4f); // Unrealized
                });

                var headerBg = Colors.Blue.Darken2;
                table.Header(header =>
                {
                    header.Cell().Background(headerBg).Padding(3).Text("Symbol").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).Text("Class").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Qty").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Avg Cost").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Price").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Mkt Value").FontColor(Colors.White).Bold().FontSize(7);
                    header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Weight").FontColor(Colors.White).Bold().FontSize(7);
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
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.AvgCost.ToString("N2", CultureInfo.InvariantCulture)).FontSize(7);
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.LastPrice > 0 ? h.LastPrice.ToString("N2", CultureInfo.InvariantCulture) : "—").FontSize(7);
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(FormatCurrency(h.MarketValue, data.Currency)).FontSize(7);
                    table.Cell().Background(rowBg).Padding(2).AlignRight().Text(h.Weight.ToString("F2", CultureInfo.InvariantCulture) + "%").FontSize(7);

                    var pnlColor = h.UnrealizedPnL >= 0 ? Colors.Green.Darken2 : Colors.Red.Darken2;
                    table.Cell().Background(rowBg).Padding(2).AlignRight()
                        .Text((h.UnrealizedPnL?.ToString("N2", CultureInfo.InvariantCulture) ?? "—")).FontSize(7).FontColor(pnlColor);
                }
            });

            // Money-flow section
            if (data.MoneyFlows.Count > 0)
            {
                column.Item().PaddingTop(16).Text("Money Flow Summary").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);

                column.Item().PaddingTop(4).Row(row =>
                {
                    row.RelativeItem().Background(Colors.Green.Lighten5).Padding(8).Column(c =>
                    {
                        c.Item().Text("Manual In").FontSize(7).FontColor(Colors.Grey.Darken1);
                        c.Item().Text(FormatCurrency(data.ManualInTotal, data.Currency)).FontSize(10).Bold();
                    });
                    row.RelativeItem().Background(Colors.Red.Lighten5).Padding(8).Column(c =>
                    {
                        c.Item().Text("Manual Out").FontSize(7).FontColor(Colors.Grey.Darken1);
                        c.Item().Text(FormatCurrency(data.ManualOutTotal, data.Currency)).FontSize(10).Bold();
                    });
                    row.RelativeItem().Background(Colors.Blue.Lighten5).Padding(8).Column(c =>
                    {
                        c.Item().Text("Closing Cash").FontSize(7).FontColor(Colors.Grey.Darken1);
                        c.Item().Text(FormatCurrency(data.ClosingCashBalance, data.Currency)).FontSize(10).Bold();
                    });
                });

                column.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.4f); // Date
                        columns.RelativeColumn(1.6f); // Type
                        columns.RelativeColumn(0.9f); // Direction
                        columns.RelativeColumn(1.6f); // Amount
                        columns.RelativeColumn(0.9f); // Currency
                        columns.RelativeColumn(1.0f); // Origin
                        columns.RelativeColumn(2.6f); // Description
                    });

                    var headerBg = Colors.Blue.Darken2;
                    table.Header(header =>
                    {
                        header.Cell().Background(headerBg).Padding(2).Text("Date").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(2).Text("Type").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(2).Text("Dir").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(2).AlignRight().Text("Amount").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(2).Text("CCY").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(2).Text("Origin").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(2).Text("Description").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    bool alt2 = false;
                    foreach (var flow in data.MoneyFlows.Take(15))
                    {
                        var bg = alt2 ? Colors.Grey.Lighten4 : Colors.White; alt2 = !alt2;
                        var isIn = flow.Direction.Equals("In", StringComparison.OrdinalIgnoreCase);
                        table.Cell().Background(bg).Padding(2).Text(flow.Date.ToString("dd-MMM-yy")).FontSize(7);
                        table.Cell().Background(bg).Padding(2).Text(flow.EntryType).FontSize(7);
                        table.Cell().Background(bg).Padding(2).Text(flow.Direction).FontSize(7).FontColor(isIn ? Colors.Green.Darken2 : Colors.Red.Darken2);
                        table.Cell().Background(bg).Padding(2).AlignRight().Text(FormatCurrency(flow.Amount, flow.Currency)).FontSize(7);
                        table.Cell().Background(bg).Padding(2).Text(flow.Currency).FontSize(7);
                        table.Cell().Background(bg).Padding(2).Text(flow.IsSystemGenerated ? "Auto" : "Manual").FontSize(7);
                        table.Cell().Background(bg).Padding(2).Text(Truncate(flow.Description, 30)).FontSize(7);
                    }
                });
            }

            column.Item().PaddingTop(12).BorderTop(1).BorderColor(Colors.Grey.Lighten2)
                .Text("This report is generated by SmartFund Management System. * Stale quotes may affect valuation accuracy.")
                .FontSize(7).Italic().FontColor(Colors.Grey.Medium);
        });
    }

    private static string FormatCurrency(decimal value, string currency)
    {
        if (Math.Abs(value) >= 1_000_000_000m)
            return $"{value / 1_000_000_000m:F2}B {currency}";
        if (Math.Abs(value) >= 1_000_000m)
            return $"{value / 1_000_000m:F2}M {currency}";
        return $"{value:N2} {currency}";
    }

    private static string Truncate(string s, int maxLen)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Length <= maxLen ? s : s[..(maxLen - 2)] + "..";
    }
}
