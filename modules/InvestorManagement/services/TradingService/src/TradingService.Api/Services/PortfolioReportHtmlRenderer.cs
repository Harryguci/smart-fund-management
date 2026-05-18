using System.Globalization;
using System.Text;
using System.Text.Json;

namespace TradingService.Api.Services;

/// <summary>
/// Renders a standalone HTML dashboard report for Fund Investment Performance & Portfolio,
/// patterned after /docs/business/report_templates/portfolio_performance_report_q1_2025.html.
/// </summary>
public static class PortfolioReportHtmlRenderer
{
    public static string Render(PortfolioReportData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"utf-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        sb.AppendLine($"<title>Portfolio Report – {Escape(data.PortfolioName)} – {Escape(data.AsOf.ToString("yyyy-MM-dd"))}</title>");
        sb.AppendLine("<script src=\"https://cdnjs.cloudflare.com/ajax/libs/Chart.js/4.4.1/chart.umd.js\"></script>");
        sb.AppendLine("<style>");
        AppendStyles(sb);
        sb.AppendLine("</style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine($"<h2 class=\"sr-only\">{Escape(data.FundName ?? data.PortfolioName)} Fund Investment Performance and Portfolio Report showing returns, allocation, transactions, and risk metrics.</h2>");

        AppendHeader(sb, data);
        AppendKpiGrid(sb, data);
        AppendTabs(sb, data);
        AppendFooter(sb, data);

        sb.AppendLine("<script>");
        AppendChartScripts(sb, data);
        sb.AppendLine("</script>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }

    private static void AppendStyles(StringBuilder sb)
    {
        sb.AppendLine(@"
:root{
  --font-sans: 'Segoe UI', system-ui, -apple-system, sans-serif;
  --color-text-primary: #1A1A2E;
  --color-text-secondary: #5F5E5A;
  --color-text-muted: #8BA8C4;
  --color-background-primary: #FFFFFF;
  --color-background-secondary: #F5F6FA;
  --color-border-primary: #D1D5DB;
  --color-border-secondary: #9CA3AF;
  --color-border-tertiary: #E5E7EB;
  --border-radius-sm: 4px;
  --border-radius-md: 8px;
  --border-radius-lg: 12px;
}
*{box-sizing:border-box;margin:0;padding:0}
body{
  font-family:var(--font-sans);
  color:var(--color-text-primary);
  background:var(--color-background-primary);
  max-width: 1024px;
  margin: 0 auto;
  padding: 1.5rem;
}
.sr-only{position:absolute;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip:rect(0,0,0,0);white-space:nowrap;border:0}

.hdr{background:#0A1628;border-radius:var(--border-radius-lg);padding:1.1rem 1.4rem;margin-bottom:.9rem}
.hdr-top{display:flex;justify-content:space-between;align-items:flex-start;gap:.5rem;flex-wrap:wrap}
.fund-nm{font-size:17px;font-weight:500;color:#C9A84C}
.fund-sb{font-size:10px;color:#A0B8D0;margin-top:2px}
.badge{font-size:10px;padding:3px 10px;border-radius:4px;background:#C9A84C22;border:0.5px solid #C9A84C66;color:#C9A84C;white-space:nowrap}
.hdr-meta{display:flex;gap:1.2rem;margin-top:.7rem;font-size:10px;color:#8BA8C4;flex-wrap:wrap}
.hdr-meta strong{color:#DCE9F5}

.kpi-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(140px,1fr));gap:9px;margin-bottom:.9rem}
.kpi{background:var(--color-background-secondary);border-radius:var(--border-radius-md);padding:.8rem 1rem;position:relative;overflow:hidden}
.kpi-lbl{font-size:10px;color:var(--color-text-secondary);margin-bottom:4px}
.kpi-val{font-size:19px;font-weight:500}
.kpi-sub{font-size:10px;color:var(--color-text-secondary);margin-top:2px}
.kpi-bar{position:absolute;bottom:0;left:0;right:0;height:3px}
.pos{color:#1A7A4A}.neg{color:#A32D2D}.gold{color:#C9A84C}.steel{color:#1B3A5C}

.tabs{display:flex;gap:0;border:0.5px solid var(--color-border-tertiary);border-radius:var(--border-radius-md);overflow:hidden;margin-bottom:.9rem}
.tab{flex:1;padding:.5rem .3rem;font-size:11px;text-align:center;cursor:pointer;border:none;background:transparent;color:var(--color-text-secondary);font-family:var(--font-sans)}
.tab.on{background:var(--color-background-secondary);color:var(--color-text-primary);font-weight:500}
.tab:hover:not(.on){background:var(--color-background-secondary)55}
.pnl{display:none}.pnl.on{display:block}

.tbl{width:100%;border-collapse:collapse;font-size:11px;table-layout:fixed}
.tbl th{background:var(--color-background-secondary);color:var(--color-text-secondary);font-weight:500;font-size:10px;padding:6px 8px;border-bottom:0.5px solid var(--color-border-tertiary)}
.tbl th.r,.tbl td.r{text-align:right}
.tbl th.c,.tbl td.c{text-align:center}
.tbl td{padding:6px 8px;border-bottom:0.5px solid var(--color-border-tertiary);color:var(--color-text-primary);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.tbl tr.sub{background:var(--color-background-secondary)55}
.tbl tr.tot td{font-weight:500;background:var(--color-background-secondary);border-top:0.5px solid var(--color-border-secondary)}
.tbl tr.grand td{font-weight:500;background:#0A1628;color:#C9A84C}
.action{display:inline-block;font-size:10px;font-weight:500;padding:1px 7px;border-radius:3px}
.buy{background:#E1F5EE;color:#0F6E56}.sell{background:#FCEBEB;color:#A32D2D}
.add{background:#EAF3DE;color:#27500A}.trim{background:#FAEEDA;color:#633806}
.cw{position:relative;width:100%;margin-bottom:.9rem}
.leg{display:flex;flex-wrap:wrap;gap:12px;margin-bottom:6px;font-size:11px;color:var(--color-text-secondary)}
.leg span{display:flex;align-items:center;gap:4px}
.leg .sq{width:10px;height:10px;border-radius:2px;flex-shrink:0}
.sec-hd{font-size:10px;font-weight:500;color:var(--color-text-secondary);letter-spacing:.07em;text-transform:uppercase;padding:.75rem 0 .35rem;margin-top:.3rem;border-top:0.5px solid var(--color-border-tertiary)}
.commentary{background:var(--color-background-secondary);border-radius:var(--border-radius-md);padding:.9rem 1rem;font-size:12px;line-height:1.65;color:var(--color-text-primary);margin-bottom:.7rem}
.commentary strong{color:var(--color-text-primary);font-weight:500}
.footer{font-size:10px;color:var(--color-text-secondary);text-align:center;padding:.75rem;background:var(--color-background-secondary);border-radius:var(--border-radius-md);margin-top:1rem;line-height:1.6}
");
    }

    private static void AppendHeader(StringBuilder sb, PortfolioReportData data)
    {
        var totalPnL = data.TotalValue - data.TotalCost;
        var returnPct = data.TotalCost > 0 ? (totalPnL / data.TotalCost) * 100m : 0m;
        var returnClass = returnPct >= 0 ? "pos" : "neg";

        sb.AppendLine("<div class=\"hdr\">");
        sb.AppendLine("  <div class=\"hdr-top\">");
        sb.AppendLine("    <div>");
        sb.AppendLine($"      <div class=\"fund-nm\">{Escape(data.FundName ?? data.PortfolioName)}</div>");
        sb.AppendLine($"      <div class=\"fund-sb\">{Escape(data.FundId ?? data.PortfolioName)} · Investment Performance & Portfolio Report · {Escape(data.PeriodLabel)}</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"badge\">PORTFOLIO REPORT</div>");
        sb.AppendLine("  </div>");
        sb.AppendLine("  <div class=\"hdr-meta\">");
        sb.AppendLine($"    <span>Period: <strong>{Escape(data.PeriodLabel)}</strong></span>");
        sb.AppendLine($"    <span>Portfolio: <strong>{Escape(data.PortfolioName)}</strong></span>");
        sb.AppendLine($"    <span>Currency: <strong>{Escape(data.Currency)}</strong></span>");
        sb.AppendLine($"    <span>As of: <strong>{Escape(data.AsOf.ToString("yyyy-MM-dd HH:mm"))} UTC</strong></span>");
        sb.AppendLine("  </div>");
        sb.AppendLine("</div>");
    }

    private static void AppendKpiGrid(StringBuilder sb, PortfolioReportData data)
    {
        var totalPnL = data.TotalValue - data.TotalCost;
        var returnPct = data.TotalCost > 0 ? (totalPnL / data.TotalCost) * 100m : 0m;
        var returnClass = returnPct >= 0 ? "pos" : "neg";
        var pnlClass = totalPnL >= 0 ? "pos" : "neg";
        var alpha = data.FundReturnPct - data.BenchmarkReturnPct;
        var alphaClass = alpha >= 0 ? "pos" : "neg";

        sb.AppendLine("<div class=\"kpi-grid\">");
        AppendKpiCard(sb, "Total Portfolio Value", FormatCurrency(data.TotalValue, data.Currency), data.Currency, "#C9A84C");
        AppendKpiCard(sb, "Unrealized P&L", $"{(totalPnL >= 0 ? "+" : "")}{FormatCurrency(totalPnL, data.Currency)}", $"{(returnPct >= 0 ? "+" : "")}{returnPct:F2}%", totalPnL >= 0 ? "#1A7A4A" : "#A32D2D");
        AppendKpiCard(sb, "Fund Return", $"{(data.FundReturnPct >= 0 ? "+" : "")}{data.FundReturnPct:F2}%", "Gross of fees", data.FundReturnPct >= 0 ? "#1A7A4A" : "#A32D2D");
        AppendKpiCard(sb, $"{data.BenchmarkName} Return", $"{(data.BenchmarkReturnPct >= 0 ? "+" : "")}{data.BenchmarkReturnPct:F2}%", "Benchmark", "#1B3A5C");
        AppendKpiCard(sb, "Alpha vs Benchmark", $"{(alpha >= 0 ? "+" : "")}{alpha:F2} pp", "Active return", alpha >= 0 ? "#0F6E56" : "#A32D2D");
        AppendKpiCard(sb, "Cash Balance", FormatCurrency(data.ClosingCashBalance, data.Currency), $"Net flow {(data.NetMoneyFlow >= 0 ? "+" : "")}{FormatCurrency(data.NetMoneyFlow, data.Currency)}", "#534AB7");
        sb.AppendLine("</div>");
    }

    private static void AppendKpiCard(StringBuilder sb, string label, string value, string sub, string accent)
    {
        sb.AppendLine($"  <div class=\"kpi\"><div class=\"kpi-lbl\">{Escape(label)}</div><div class=\"kpi-val\">{Escape(value)}</div><div class=\"kpi-sub\">{Escape(sub)}</div><div class=\"kpi-bar\" style=\"background:{accent}\"></div></div>");
    }

    private static void AppendTabs(StringBuilder sb, PortfolioReportData data)
    {
        // Tabs
        sb.AppendLine("<div class=\"tabs\">");
        sb.AppendLine("  <button class=\"tab on\" onclick=\"sw('alloc')\">Allocation</button>");
        sb.AppendLine("  <button class=\"tab\" onclick=\"sw('perf')\">Performance</button>");
        sb.AppendLine("  <button class=\"tab\" onclick=\"sw('holdings')\">Holdings</button>");
        sb.AppendLine("  <button class=\"tab\" onclick=\"sw('txn')\">Transactions</button>");
        sb.AppendLine("</div>");

        // Allocation tab
        sb.AppendLine("<div id=\"p-alloc\" class=\"pnl on\">");
        AppendAllocationTab(sb, data);
        sb.AppendLine("</div>");

        // Performance tab
        sb.AppendLine("<div id=\"p-perf\" class=\"pnl\">");
        AppendPerformanceTab(sb, data);
        sb.AppendLine("</div>");

        // Holdings tab
        sb.AppendLine("<div id=\"p-holdings\" class=\"pnl\">");
        AppendHoldingsTab(sb, data);
        sb.AppendLine("</div>");

        // Transactions tab
        sb.AppendLine("<div id=\"p-txn\" class=\"pnl\">");
        AppendTransactionsTab(sb, data);
        sb.AppendLine("</div>");
    }

    private static void AppendAllocationTab(StringBuilder sb, PortfolioReportData data)
    {
        var colors = new[] { "#1B3A5C", "#0F6E56", "#C9A84C", "#534AB7", "#1A7A4A", "#BA7517" };

        sb.AppendLine("<div class=\"leg\">");
        for (int i = 0; i < data.Allocations.Count && i < colors.Length; i++)
        {
            var a = data.Allocations[i];
            sb.AppendLine($"  <span><span class=\"sq\" style=\"background:{colors[i]}\"></span>{Escape(a.AssetClass)} {a.Weight:F1}%</span>");
        }
        sb.AppendLine("</div>");
        sb.AppendLine("<div class=\"cw\" style=\"height:230px\"><canvas id=\"allocChart\" role=\"img\" aria-label=\"Doughnut chart showing asset allocation\">Asset allocation: " + string.Join(", ", data.Allocations.Select(a => $"{a.AssetClass} {a.Weight:F1}%")) + "</canvas></div>");

        // Allocation table
        sb.AppendLine("<div class=\"sec-hd\" style=\"border-top:none;padding-top:0\">Asset Allocation Breakdown</div>");
        sb.AppendLine("<table class=\"tbl\">");
        sb.AppendLine("<thead><tr><th>Asset Class</th><th class=\"r\">Market Value</th><th class=\"r\">Weight</th></tr></thead>");
        sb.AppendLine("<tbody>");
        foreach (var a in data.Allocations)
        {
            sb.AppendLine($"<tr><td>{Escape(a.AssetClass)}</td><td class=\"r\">{FormatCurrency(a.MarketValue, data.Currency)}</td><td class=\"r\">{a.Weight:F2}%</td></tr>");
        }
        sb.AppendLine($"<tr class=\"grand\"><td>Total</td><td class=\"r\">{FormatCurrency(data.TotalValue, data.Currency)}</td><td class=\"r\">100.00%</td></tr>");
        sb.AppendLine("</tbody></table>");
    }

    private static void AppendPerformanceTab(StringBuilder sb, PortfolioReportData data)
    {
        var totalPnL = data.TotalValue - data.TotalCost;
        var returnPct = data.TotalCost > 0 ? (totalPnL / data.TotalCost) * 100m : 0m;

        sb.AppendLine("<div class=\"sec-hd\" style=\"border-top:none;padding-top:0\">Return Summary</div>");
        sb.AppendLine("<table class=\"tbl\">");
        sb.AppendLine("<thead><tr><th>Metric</th><th class=\"r\">Value</th></tr></thead>");
        sb.AppendLine("<tbody>");
        sb.AppendLine($"<tr><td>Total Portfolio Value</td><td class=\"r\">{FormatCurrency(data.TotalValue, data.Currency)}</td></tr>");
        sb.AppendLine($"<tr class=\"sub\"><td>Total Cost Basis</td><td class=\"r\">{FormatCurrency(data.TotalCost, data.Currency)}</td></tr>");
        sb.AppendLine($"<tr><td>Unrealized P&L</td><td class=\"r {(totalPnL >= 0 ? "pos" : "neg")}\">{(totalPnL >= 0 ? "+" : "")}{FormatCurrency(totalPnL, data.Currency)}</td></tr>");
        sb.AppendLine($"<tr class=\"sub\"><td>Return %</td><td class=\"r {(returnPct >= 0 ? "pos" : "neg")}\">{(returnPct >= 0 ? "+" : "")}{returnPct:F2}%</td></tr>");
        sb.AppendLine($"<tr><td>Fund Return (period)</td><td class=\"r {(data.FundReturnPct >= 0 ? "pos" : "neg")}\">{(data.FundReturnPct >= 0 ? "+" : "")}{data.FundReturnPct:F2}%</td></tr>");
        sb.AppendLine($"<tr class=\"sub\"><td>{Escape(data.BenchmarkName)} Return</td><td class=\"r\">{(data.BenchmarkReturnPct >= 0 ? "+" : "")}{data.BenchmarkReturnPct:F2}%</td></tr>");
        sb.AppendLine($"<tr class=\"grand\"><td>Active Return (Alpha)</td><td class=\"r {(data.FundReturnPct - data.BenchmarkReturnPct >= 0 ? "pos" : "neg")}\">{(data.FundReturnPct - data.BenchmarkReturnPct >= 0 ? "+" : "")}{(data.FundReturnPct - data.BenchmarkReturnPct):F2} pp</td></tr>");
        sb.AppendLine("</tbody></table>");
    }

    private static void AppendHoldingsTab(StringBuilder sb, PortfolioReportData data)
    {
        sb.AppendLine("<div class=\"sec-hd\" style=\"border-top:none;padding-top:0\">Top Holdings by Weight</div>");
        sb.AppendLine("<table class=\"tbl\">");
        sb.AppendLine("<thead><tr><th>Symbol</th><th class=\"c\">Class</th><th class=\"r\">Qty</th><th class=\"r\">Avg Cost</th><th class=\"r\">Last Price</th><th class=\"r\">Mkt Value</th><th class=\"r\">Return</th><th class=\"r\">Weight</th></tr></thead>");
        sb.AppendLine("<tbody>");
        foreach (var h in data.Holdings.Take(15))
        {
            var ret = h.UnrealizedPnL.HasValue && h.CostBasis != 0
                ? (h.UnrealizedPnL.Value / h.CostBasis) * 100m : 0m;
            var retClass = ret >= 0 ? "pos" : "neg";
            sb.AppendLine($"<tr><td>{Escape(h.Symbol)}</td><td class=\"c\">{Escape(h.AssetClass)}</td><td class=\"r\">{h.Quantity:N0}</td><td class=\"r\">{h.AvgCost:N6}</td><td class=\"r\">{h.LastPrice:N6}</td><td class=\"r\">{FormatCurrency(h.MarketValue, data.Currency)}</td><td class=\"r {retClass}\">{(ret >= 0 ? "+" : "")}{ret:F2}%</td><td class=\"r\">{h.Weight:F2}%</td></tr>");
        }
        sb.AppendLine($"<tr class=\"grand\"><td colspan=\"6\">Total ({data.Holdings.Count} positions)</td><td class=\"r\">—</td><td class=\"r\">100.00%</td></tr>");
        sb.AppendLine("</tbody></table>");
    }

    private static void AppendTransactionsTab(StringBuilder sb, PortfolioReportData data)
    {
        sb.AppendLine("<div class=\"kpi-grid\" style=\"grid-template-columns:repeat(4,1fr);margin-bottom:.75rem\">");
        AppendKpiCard(sb, "Trade Buys", data.BuyCount.ToString(), FormatCurrency(data.BuyTotalValue, data.Currency), "#1A7A4A");
        AppendKpiCard(sb, "Trade Sells", data.SellCount.ToString(), FormatCurrency(data.SellTotalValue, data.Currency), "#A32D2D");
        AppendKpiCard(sb, "Manual In / Out", $"{FormatCurrency(data.ManualInTotal, data.Currency)} / {FormatCurrency(data.ManualOutTotal, data.Currency)}", "", "#1B3A5C");
        AppendKpiCard(sb, "Opening / Closing Cash", $"{FormatCurrency(data.OpeningCashBalance, data.Currency)} / {FormatCurrency(data.ClosingCashBalance, data.Currency)}", "", "#0F6E56");
        sb.AppendLine("</div>");

        if (data.MoneyFlows.Count == 0)
        {
            sb.AppendLine("<p style=\"font-size:12px;color:var(--color-text-secondary);padding:1rem;text-align:center\">No money-flow data available for this period.</p>");
            return;
        }

        sb.AppendLine("<table class=\"tbl\">");
        sb.AppendLine("<thead><tr><th>Date</th><th>Type</th><th class=\"c\">Direction</th><th class=\"r\">Amount</th><th>Currency</th><th class=\"c\">Origin</th><th>Description</th></tr></thead>");
        sb.AppendLine("<tbody>");

        foreach (var flow in data.MoneyFlows.Take(20))
        {
            var actionClass = flow.Direction.Equals("In", StringComparison.OrdinalIgnoreCase) ? "buy" : "sell";
            sb.AppendLine($"<tr><td>{flow.Date:dd-MMM}</td><td>{Escape(flow.EntryType)}</td><td class=\"c\"><span class=\"action {actionClass}\">{Escape(flow.Direction.ToUpperInvariant())}</span></td><td class=\"r\">{FormatCurrency(flow.Amount, flow.Currency)}</td><td>{Escape(flow.Currency)}</td><td class=\"c\">{(flow.IsSystemGenerated ? "AUTO" : "MANUAL")}</td><td>{Escape(Truncate(flow.Description, 40))}</td></tr>");
        }

        sb.AppendLine("</tbody></table>");

        if (data.MoneyFlows.Count > 20)
        {
            sb.AppendLine($"<p style=\"font-size:11px;color:var(--color-text-secondary);margin-top:.5rem\">Showing 20 of {data.MoneyFlows.Count} money-flow entries.</p>");
        }
    }

    private static void AppendFooter(StringBuilder sb, PortfolioReportData data)
    {
        sb.AppendLine("<div class=\"footer\">");
        sb.AppendLine($"CONFIDENTIAL — For authorized recipients only &nbsp;·&nbsp; Portfolio: {Escape(data.PortfolioName)} &nbsp;·&nbsp; Generated {Escape(data.AsOf.ToString("yyyy-MM-dd HH:mm"))} UTC &nbsp;·&nbsp; SmartFund Management System");
        sb.AppendLine("</div>");
    }

    private static void AppendChartScripts(StringBuilder sb, PortfolioReportData data)
    {
        var colors = new[] { "#1B3A5C", "#0F6E56", "#C9A84C", "#534AB7", "#1A7A4A", "#BA7517" };

        // Allocation doughnut chart data
        var allocLabels = JsonSerializer.Serialize(data.Allocations.Select(a => a.AssetClass));
        var allocValues = JsonSerializer.Serialize(data.Allocations.Select(a => Math.Round(a.Weight, 1)));
        var allocColors = JsonSerializer.Serialize(data.Allocations.Select((_, i) => colors[i % colors.Length]));

        sb.AppendLine(@"
function sw(name){
  document.querySelectorAll('.tab').forEach(t=>t.classList.remove('on'));
  document.querySelectorAll('.pnl').forEach(p=>p.classList.remove('on'));
  document.querySelector('[onclick=""sw(\'' + name + '\')""]').classList.add('on');
  document.getElementById('p-'+name).classList.add('on');
}");

        // Doughnut chart
        sb.AppendLine($@"
new Chart(document.getElementById('allocChart'),{{
  type:'doughnut',
  data:{{
    labels:{allocLabels},
    datasets:[{{data:{allocValues},backgroundColor:{allocColors},borderWidth:2,borderColor:'#fff'}}]
  }},
  options:{{responsive:true,maintainAspectRatio:false,cutout:'62%',plugins:{{legend:{{display:false}}}},tooltip:{{callbacks:{{label:ctx=>`${{ctx.label}}: ${{ctx.raw}}%`}}}}}}
}});");
    }

    private static string Escape(string s)
    {
        return System.Net.WebUtility.HtmlEncode(s ?? string.Empty);
    }

    private static string FormatCurrency(decimal value, string currency)
    {
        if (value >= 1_000_000_000m)
            return $"{(value / 1_000_000_000m):F2}B";
        if (value >= 1_000_000m)
            return $"{(value / 1_000_000m):F2}M";
        return value.ToString("N2", CultureInfo.InvariantCulture);
    }

    private static string Truncate(string s, int maxLen)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Length <= maxLen ? s : s[..(maxLen - 3)] + "...";
    }
}
