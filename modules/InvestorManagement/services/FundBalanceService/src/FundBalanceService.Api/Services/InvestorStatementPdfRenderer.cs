using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FundBalanceService.Api.Services;

public static class InvestorStatementPdfRenderer
{
    public static byte[] Render(InvestorStatementData data)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("DejaVu Sans"));

                page.Header().Element(c => ComposeHeader(c, data));
                page.Content().Element(c => ComposeContent(c, data));
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("SmartFund Management System — Investor Statement — ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void ComposeHeader(IContainer container, InvestorStatementData data)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text("SmartFund").FontSize(20).Bold().FontColor(Colors.Blue.Darken3);
                    c.Item().Text("Investor Balance & Transaction Statement").FontSize(14).SemiBold().FontColor(Colors.Grey.Darken2);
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

                table.Cell().Text("Investor:").SemiBold();
                table.Cell().Text(data.InvestorName);
                table.Cell().Text("Email:").SemiBold();
                table.Cell().Text(data.InvestorEmail);
                table.Cell().Text("Investor ID:").SemiBold();
                table.Cell().Text(data.InvestorId);
                table.Cell().Text("Generated:").SemiBold();
                table.Cell().Text(data.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss") + " UTC");
            });
        });
    }

    private static void ComposeContent(IContainer container, InvestorStatementData data)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // Summary KPI
            column.Item().Row(row =>
            {
                row.RelativeItem().Background(Colors.Blue.Lighten5).Padding(10).Column(kpi =>
                {
                    kpi.Item().Text("Portfolio Value").FontSize(8).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(data.TotalPortfolioValue.ToString("N2", CultureInfo.InvariantCulture)).FontSize(14).Bold();
                });
                row.RelativeItem().Background(Colors.Green.Lighten5).Padding(10).Column(kpi =>
                {
                    kpi.Item().Text("Total Units").FontSize(8).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(data.TotalUnits.ToString("N4", CultureInfo.InvariantCulture)).FontSize(14).Bold();
                });
                row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(kpi =>
                {
                    kpi.Item().Text("Fund Positions").FontSize(8).FontColor(Colors.Grey.Darken1);
                    kpi.Item().Text(data.Positions.Count.ToString()).FontSize(14).Bold();
                });
            });

            // Positions Section
            if (data.Positions.Count > 0)
            {
                column.Item().PaddingTop(16).Text("Current Positions").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);

                column.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.5f); // Fund
                        columns.RelativeColumn(1.2f);  // Units
                        columns.RelativeColumn(1.5f);  // NAV/Unit
                        columns.RelativeColumn(2);     // Market Value
                    });

                    var headerBg = Colors.Blue.Darken2;
                    table.Header(header =>
                    {
                        header.Cell().Background(headerBg).Padding(3).Text("Fund").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Units").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).AlignRight().Text("NAV/Unit").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Market Value").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    bool alternate = false;
                    foreach (var pos in data.Positions)
                    {
                        var rowBg = alternate ? Colors.Grey.Lighten4 : Colors.White;
                        alternate = !alternate;

                        table.Cell().Background(rowBg).Padding(2).Text(pos.FundName).FontSize(7);
                        table.Cell().Background(rowBg).Padding(2).AlignRight().Text(pos.Units.ToString("N4", CultureInfo.InvariantCulture)).FontSize(7);
                        table.Cell().Background(rowBg).Padding(2).AlignRight().Text(pos.NavPerUnit.ToString("N2", CultureInfo.InvariantCulture)).FontSize(7);
                        table.Cell().Background(rowBg).Padding(2).AlignRight().Text(pos.MarketValue.ToString("N2", CultureInfo.InvariantCulture)).FontSize(7);
                    }
                });
            }

            // Transactions Section
            if (data.Transactions.Count > 0)
            {
                column.Item().PaddingTop(16).Text("Transaction History").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);

                column.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.2f);  // Date
                        columns.RelativeColumn(1.5f);  // Fund
                        columns.RelativeColumn(1.5f);  // Type
                        columns.RelativeColumn(1.2f);  // Units
                        columns.RelativeColumn(2);     // Amount
                        columns.RelativeColumn(1);     // Status
                    });

                    var headerBg = Colors.Blue.Darken2;
                    table.Header(header =>
                    {
                        header.Cell().Background(headerBg).Padding(3).Text("Date").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).Text("Fund").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).Text("Type").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Units").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).AlignRight().Text("Amount").FontColor(Colors.White).Bold().FontSize(7);
                        header.Cell().Background(headerBg).Padding(3).Text("Status").FontColor(Colors.White).Bold().FontSize(7);
                    });

                    bool alternate = false;
                    foreach (var tx in data.Transactions)
                    {
                        var rowBg = alternate ? Colors.Grey.Lighten4 : Colors.White;
                        alternate = !alternate;

                        var typeColor = tx.Type == "Subscription" ? Colors.Green.Darken2 : Colors.Red.Darken2;

                        table.Cell().Background(rowBg).Padding(2).Text(tx.OccurredAt.ToString("yyyy-MM-dd")).FontSize(7);
                        table.Cell().Background(rowBg).Padding(2).Text(tx.FundName).FontSize(7);
                        table.Cell().Background(rowBg).Padding(2).Text(tx.Type).FontSize(7).FontColor(typeColor);
                        table.Cell().Background(rowBg).Padding(2).AlignRight().Text(tx.Units.ToString("N4", CultureInfo.InvariantCulture)).FontSize(7);
                        table.Cell().Background(rowBg).Padding(2).AlignRight().Text(tx.Amount.ToString("N2", CultureInfo.InvariantCulture) + " " + tx.Currency).FontSize(7);
                        table.Cell().Background(rowBg).Padding(2).Text(tx.Status).FontSize(7);
                    }
                });
            }

            column.Item().PaddingTop(12).BorderTop(1).BorderColor(Colors.Grey.Lighten2)
                .Text("This statement is generated by SmartFund Management System and reflects the investor's holdings and transactions at the time of generation.")
                .FontSize(7).Italic().FontColor(Colors.Grey.Medium);
        });
    }
}