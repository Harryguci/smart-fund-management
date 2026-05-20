using System.Text;
using System.Text.Json;
using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Services;

/// <summary>
/// Renders a standalone HTML dashboard report for NAV data,
/// patterned after /docs/business/report_templates/nav_report_dashboard.html.
/// Designed for investor delivery (email attachment or direct view).
/// </summary>
public static class NavExportHtmlRenderer
{
    public static string Render(NavReportDataDto data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"vi\">");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"utf-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        sb.AppendLine($"<title>Báo cáo NAV - {Escape(data.FundName)} - {Escape(data.ValuationDate)}</title>");
        sb.AppendLine("<script src=\"https://cdnjs.cloudflare.com/ajax/libs/Chart.js/4.4.1/chart.umd.js\"></script>");
        sb.AppendLine("<style>");
        AppendStyles(sb);
        sb.AppendLine("</style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine($"<h2 class=\"sr-only\">Báo cáo giá trị tài sản ròng (NAV) cho {Escape(data.FundName)}, ngày định giá {Escape(data.ValuationDate)}.</h2>");

        AppendHeader(sb, data);
        AppendNavHero(sb, data);
        AppendMetrics(sb, data);
        AppendTabs(sb, data);
        AppendFooter(sb, data);

        sb.AppendLine("<script>");
        AppendCharts(sb, data);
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
  --color-text-info: #2563EB;
  --color-text-warning: #C9A84C;
  --color-text-success: #1A7A4A;
  --color-text-danger: #A32D2D;
  --color-background-primary: #FFFFFF;
  --color-background-secondary: #F5F6FA;
  --color-background-info: #E6F0FF;
  --color-background-warning: #FFF8E6;
  --color-background-success: #E6F7EE;
  --color-background-danger: #FDE8E8;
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
  max-width: 960px;
  margin: 0 auto;
  padding: 1.5rem;
}
.sr-only{position:absolute;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;clip:rect(0,0,0,0);white-space:nowrap;border:0}

.hdr{
  background:linear-gradient(135deg,#0D1F3C 0%,#1E3A5F 100%);
  border-radius:var(--border-radius-lg);
  padding:1.25rem 1.5rem;
  margin-bottom:1rem;
}
.hdr-top{display:flex;justify-content:space-between;align-items:flex-start;flex-wrap:wrap;gap:.5rem}
.fund-name{font-size:18px;font-weight:500;color:#C9A84C;letter-spacing:.03em}
.fund-sub{font-size:11px;color:#A0B8D0;margin-top:3px}
.badge{
  background:#C9A84C22;
  border:0.5px solid #C9A84C66;
  color:#C9A84C;
  font-size:10px;
  padding:3px 10px;
  border-radius:4px;
}
.date-row{display:flex;gap:1.5rem;margin-top:.75rem;font-size:11px;color:#8BA8C4;flex-wrap:wrap}
.date-row span strong{color:#DCE9F5}

.nav-box{
  background:#0D1F3C;
  border-radius:var(--border-radius-lg);
  padding:1.25rem 1.5rem;
  display:flex;
  align-items:center;
  justify-content:space-between;
  gap:1rem;
  flex-wrap:wrap;
  margin-bottom:1rem;
}
.nav-label{font-size:12px;color:#8BA8C4}
.nav-val{font-size:32px;font-weight:500;color:#C9A84C;letter-spacing:.01em}
.nav-change{font-size:13px;padding:3px 10px;border-radius:4px}

.metrics{
  display:grid;
  grid-template-columns:repeat(auto-fit,minmax(160px,1fr));
  gap:10px;
  margin-bottom:1rem;
}
.mc{
  background:var(--color-background-secondary);
  border-radius:var(--border-radius-md);
  padding:.9rem 1rem;
  position:relative;
  overflow:hidden;
}
.mc-label{font-size:11px;color:var(--color-text-secondary);margin-bottom:5px}
.mc-value{font-size:20px;font-weight:500}
.mc-sub{font-size:10px;color:var(--color-text-secondary);margin-top:3px}
.mc-accent{position:absolute;bottom:0;left:0;right:0;height:3px}

.tabs{
  display:flex;
  gap:0;
  margin-bottom:1rem;
  border:0.5px solid var(--color-border-tertiary);
  border-radius:var(--border-radius-md);
  overflow:hidden;
}
.tab{
  flex:1;
  padding:.55rem .5rem;
  font-size:12px;
  text-align:center;
  cursor:pointer;
  border:none;
  background:transparent;
  color:var(--color-text-secondary);
  transition:background .15s;
  font-family:var(--font-sans);
}
.tab.active{background:var(--color-background-secondary);color:var(--color-text-primary);font-weight:500}
.tab:hover:not(.active){background:var(--color-background-secondary)44}
.panel{display:none}
.panel.active{display:block}

.tbl{
  width:100%;
  border-collapse:collapse;
  font-size:12px;
}
.tbl th{
  background:var(--color-background-secondary);
  color:var(--color-text-secondary);
  font-weight:500;
  font-size:11px;
  padding:7px 10px;
  text-align:left;
  border-bottom:0.5px solid var(--color-border-tertiary);
}
.tbl th.r{text-align:right}
.tbl td{
  padding:7px 10px;
  border-bottom:0.5px solid var(--color-border-tertiary);
  color:var(--color-text-primary);
}
.tbl td.r{text-align:right;font-variant-numeric:tabular-nums}
.tbl tr.total td{
  font-weight:500;
  background:var(--color-background-secondary);
  border-top:0.5px solid var(--color-border-secondary);
}
.tbl tr.grand td{
  font-weight:500;
  background:#0D1F3C;
  color:#C9A84C;
}

.chart-wrap{position:relative;width:100%;height:220px;margin-bottom:1rem}

.footer{
  font-size:10px;
  color:var(--color-text-secondary);
  text-align:center;
  padding:.75rem;
  background:var(--color-background-secondary);
  border-radius:var(--border-radius-md);
  margin-top:1rem;
  line-height:1.6;
}
");
    }

    private static void AppendHeader(StringBuilder sb, NavReportDataDto data)
    {
        sb.AppendLine("<div class=\"hdr\">");
        sb.AppendLine("  <div class=\"hdr-top\">");
        sb.AppendLine("    <div>");
        sb.AppendLine($"      <div class=\"fund-name\">{Escape(data.FundName.ToUpperInvariant())}</div>");
        sb.AppendLine($"      <div class=\"fund-sub\">{Escape(data.FundSubtitle)}</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"badge\">NAV HÀNG NGÀY</div>");
        sb.AppendLine("  </div>");
        sb.AppendLine("  <div class=\"date-row\">");
        sb.AppendLine($"    <span>Ngày định giá: <strong>{Escape(data.ValuationDate)}</strong></span>");
        sb.AppendLine($"    <span>Mã báo cáo: <strong>{Escape(data.ReportRef)}</strong></span>");
        sb.AppendLine($"    <span>Thời điểm tạo: <strong>{Escape(data.GeneratedAt)}</strong></span>");
        sb.AppendLine($"    <span>Căn cứ: <strong>{Escape(data.Regulation)}</strong></span>");
        sb.AppendLine("  </div>");
        sb.AppendLine("</div>");
    }

    private static void AppendNavHero(StringBuilder sb, NavReportDataDto data)
    {
        var changeClass = data.IsPositiveDay ? "pos" : "neg";
        var changeSymbol = data.IsPositiveDay ? "▲" : "▼";
        sb.AppendLine("<div class=\"nav-box\">");
        sb.AppendLine("  <div>");
        sb.AppendLine("    <div class=\"nav-label\">NAV trên mỗi chứng chỉ</div>");
        sb.AppendLine($"    <div class=\"nav-val\">{Escape(data.NavPerCertFormatted)}</div>");
        sb.AppendLine("  </div>");
        sb.AppendLine("  <div style=\"text-align:right\">");
        sb.AppendLine($"    <div class=\"nav-label\" style=\"margin-bottom:6px\">So với ngày trước ({Escape(data.PriorDate)}: {Escape(data.PriorNavPerCert.ToString("N2"))})</div>");
        sb.AppendLine($"    <span class=\"nav-change {changeClass}\" style=\"color:#1A7A4A;background:#1A7A4A22\">{Escape(changeSymbol + " " + data.DayChangeAbsoluteFormatted + " &nbsp;(" + data.DayChangePercentFormatted + ")")}</span>");
        sb.AppendLine($"    <div style=\"font-size:11px;color:#8BA8C4;margin-top:6px\">Tỷ suất sinh lời từ khi thành lập ({Escape(data.InceptionDate)}): <strong style=\"color:#C9A84C\">{data.ReturnSinceInceptionFormatted}</strong></div>");
        sb.AppendLine("  </div>");
        sb.AppendLine("</div>");
    }

    private static void AppendMetrics(StringBuilder sb, NavReportDataDto data)
    {
        sb.AppendLine("<div class=\"metrics\">");
        AppendMetricCard(sb, "Tổng tài sản", data.AssetsFormatted, "Đồng Việt Nam", "#2563EB");
        AppendMetricCard(sb, "Tổng nợ phải trả", data.LiabilitiesFormatted, "Phí + khoản mua lại phải trả", "#A32D2D");
        AppendMetricCard(sb, "Tài sản ròng (NAV quỹ)", data.NavFormatted, "Tổng tài sản - nợ phải trả", "#C9A84C");
        AppendMetricCard(sb, "Chứng chỉ đang lưu hành", data.CertificatesFormatted, $"+{Escape(data.CertificatesIssuedFormatted)} phát hành, -{Escape(data.CertificatesRedeemedFormatted)} mua lại", "#0F6E56");
        sb.AppendLine("</div>");
    }

    private static void AppendMetricCard(StringBuilder sb, string label, string value, string sub, string accent)
    {
        sb.AppendLine("  <div class=\"mc\">");
        sb.AppendLine($"    <div class=\"mc-label\">{Escape(label)}</div>");
        sb.AppendLine($"    <div class=\"mc-value\">{Escape(value)}</div>");
        sb.AppendLine($"    <div class=\"mc-sub\">{Escape(sub)}</div>");
        sb.AppendLine($"    <div class=\"mc-accent\" style=\"background:{accent}\"></div>");
        sb.AppendLine("  </div>");
    }

    private static void AppendTabs(StringBuilder sb, NavReportDataDto data)
    {
        // Tabs
        sb.AppendLine("<div class=\"tabs\">");
        sb.AppendLine("  <button class=\"tab active\" onclick=\"switchTab('assets')\">Tài sản</button>");
        sb.AppendLine("  <button class=\"tab\" onclick=\"switchTab('liabilities')\">Nợ phải trả</button>");
        sb.AppendLine("  <button class=\"tab\" onclick=\"switchTab('certificates')\">Chứng chỉ</button>");
        sb.AppendLine("  <button class=\"tab\" onclick=\"switchTab('performance')\">Hiệu suất</button>");
        sb.AppendLine("</div>");

        // Tab panels
        sb.AppendLine("<div id=\"tab-assets\" class=\"panel active\">");
        AppendAssetsTab(sb, data);
        sb.AppendLine("</div>");

        sb.AppendLine("<div id=\"tab-liabilities\" class=\"panel\">");
        AppendLiabilitiesTab(sb, data);
        sb.AppendLine("</div>");

        sb.AppendLine("<div id=\"tab-certificates\" class=\"panel\">");
        AppendCertificatesTab(sb, data);
        sb.AppendLine("</div>");

        sb.AppendLine("<div id=\"tab-performance\" class=\"panel\">");
        AppendPerformanceTab(sb, data);
        sb.AppendLine("</div>");
    }

    private static void AppendAssetsTab(StringBuilder sb, NavReportDataDto data)
    {
        sb.AppendLine("<div class=\"chart-wrap\">");
        sb.AppendLine("  <canvas id=\"assetChart\" role=\"img\" aria-label=\"Biểu đồ vòng tròn thể hiện phân bổ tài sản\"></canvas>");
        sb.AppendLine("</div>");
        sb.AppendLine("<table class=\"tbl\">");
        sb.AppendLine("<thead><tr><th>Tài sản</th><th class=\"r\">Số tiền (VND)</th><th class=\"r\">% tài sản</th></tr></thead>");
        sb.AppendLine("<tbody>");

        // Cash & Equivalents
        var cashPct = data.AssetAllocationChartPct.Count > 0 ? data.AssetAllocationChartPct[0] : 7.29m;
        var equityPct = data.AssetAllocationChartPct.Count > 1 ? data.AssetAllocationChartPct[1] : 70.60m;
        var otherPct = data.AssetAllocationChartPct.Count > 2 ? data.AssetAllocationChartPct[2] : 1.32m;
        var cashAmount = data.TotalAssets * cashPct / 100m;
        var equityAmount = data.TotalAssets * equityPct / 100m;
        var otherAmount = data.TotalAssets - cashAmount - equityAmount;

        sb.AppendLine($"<tr><td colspan=\"3\" style=\"padding:4px 10px;font-size:10px;font-weight:500;color:var(--color-text-secondary);background:var(--color-background-secondary)\">A · Tiền và tương đương tiền</td></tr>");
        sb.AppendLine($"<tr><td style=\"padding-left:24px\">Tiền gửi tại ngân hàng - tài khoản thanh toán</td><td class=\"r\">{FormatNumber(cashAmount)}</td><td class=\"r\">{cashPct:N2}%</td></tr>");
        sb.AppendLine($"<tr class=\"total\"><td>Tổng phụ: Tiền và tương đương tiền</td><td class=\"r\">{FormatNumber(cashAmount)}</td><td class=\"r\">{cashPct:N2}%</td></tr>");

        sb.AppendLine($"<tr><td colspan=\"3\" style=\"padding:4px 10px;font-size:10px;font-weight:500;color:var(--color-text-secondary);background:var(--color-background-secondary)\">B · Chứng khoán vốn niêm yết (định giá theo thị trường)</td></tr>");
        sb.AppendLine($"<tr><td style=\"padding-left:24px\">Danh mục cổ phiếu niêm yết</td><td class=\"r\">{FormatNumber(equityAmount)}</td><td class=\"r\">{equityPct:N2}%</td></tr>");
        sb.AppendLine($"<tr class=\"total\"><td>Tổng phụ: Cổ phiếu niêm yết</td><td class=\"r\">{FormatNumber(equityAmount)}</td><td class=\"r\">{equityPct:N2}%</td></tr>");

        sb.AppendLine($"<tr><td colspan=\"3\" style=\"padding:4px 10px;font-size:10px;font-weight:500;color:var(--color-text-secondary);background:var(--color-background-secondary)\">C · Tài sản khác và khoản phải thu</td></tr>");
        sb.AppendLine($"<tr><td style=\"padding-left:24px\">Cổ tức + khoản đăng ký mua phải thu</td><td class=\"r\">{FormatNumber(otherAmount)}</td><td class=\"r\">{otherPct:N2}%</td></tr>");
        sb.AppendLine($"<tr class=\"total\"><td>Tổng phụ: Tài sản khác</td><td class=\"r\">{FormatNumber(otherAmount)}</td><td class=\"r\">{otherPct:N2}%</td></tr>");

        sb.AppendLine($"<tr class=\"grand\"><td>★ TỔNG TÀI SẢN</td><td class=\"r\">{FormatNumber(data.TotalAssets)}</td><td class=\"r\">100.00%</td></tr>");

        sb.AppendLine("</tbody></table>");
    }

    private static void AppendLiabilitiesTab(StringBuilder sb, NavReportDataDto data)
    {
        sb.AppendLine("<table class=\"tbl\">");
        sb.AppendLine("<thead><tr><th>Nợ phải trả</th><th class=\"r\">Số tiền (VND)</th><th class=\"r\">Căn cứ</th></tr></thead>");
        sb.AppendLine("<tbody>");
        if (data.LiabilityLines.Count > 0)
        {
            foreach (var line in data.LiabilityLines)
            {
                sb.AppendLine(
                    $"<tr><td>{Escape(line.DisplayName)}</td>" +
                    $"<td class=\"r\">{FormatNumber(line.Amount)}</td>" +
                    $"<td class=\"r\" style=\"font-size:11px;color:var(--color-text-secondary)\">{Escape(line.Basis)}</td></tr>");
            }
        }
        else
        {
            sb.AppendLine("<tr><td colspan=\"3\" style=\"color:var(--color-text-secondary)\">Chưa có chi tiết khoản nợ — chỉ hiển thị tổng từ kỳ tính NAV gần nhất.</td></tr>");
        }

        sb.AppendLine($"<tr class=\"grand\"><td>★ TỔNG NỢ PHẢI TRẢ</td><td class=\"r\">{FormatNumber(data.TotalLiabilities)}</td><td class=\"r\">—</td></tr>");
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<div style=\"margin-top:1rem;padding:1rem;background:var(--color-background-secondary);border-radius:var(--border-radius-md);font-size:12px;color:var(--color-text-secondary)\">");
        sb.AppendLine("<strong style=\"color:var(--color-text-primary)\">Lưu ý:</strong> Tất cả các khoản phí được ghi nhận hằng ngày theo bản cáo bạch của Quỹ và Thông tư 98/2020/TT-BTC. Phí hiệu suất chỉ là tạm tính và sẽ chốt vào ngày quyết toán năm.");
        sb.AppendLine("</div>");
    }

    private static void AppendCertificatesTab(StringBuilder sb, NavReportDataDto data)
    {
        sb.AppendLine("<div class=\"chart-wrap\">");
        sb.AppendLine("  <canvas id=\"certChart\" role=\"img\" aria-label=\"Biểu đồ cột thể hiện biến động chứng chỉ\"></canvas>");
        sb.AppendLine("</div>");

        sb.AppendLine("<div style=\"display:grid;grid-template-columns:1fr 1fr 1fr;gap:10px;margin-bottom:1rem\">");
        sb.AppendLine($"<div style=\"background:var(--color-background-secondary);border-radius:var(--border-radius-md);padding:.85rem 1rem\"><div style=\"font-size:10px;color:var(--color-text-secondary);margin-bottom:4px\">Chứng chỉ đầu kỳ</div><div style=\"font-size:17px;font-weight:500\">{Escape(data.OpeningCertificates.ToString("N0"))}</div></div>");
        sb.AppendLine($"<div style=\"background:var(--color-background-secondary);border-radius:var(--border-radius-md);padding:.85rem 1rem\"><div style=\"font-size:10px;color:var(--color-text-secondary);margin-bottom:4px\">Phát hành (đăng ký mua)</div><div style=\"font-size:17px;font-weight:500;color:#1A7A4A\">+{Escape(data.CertificatesIssuedFormatted)}</div></div>");
        sb.AppendLine($"<div style=\"background:var(--color-background-secondary);border-radius:var(--border-radius-md);padding:.85rem 1rem\"><div style=\"font-size:10px;color:var(--color-text-secondary);margin-bottom:4px\">Mua lại</div><div style=\"font-size:17px;font-weight:500;color:#A32D2D\">-{Escape(data.CertificatesRedeemedFormatted)}</div></div>");
        sb.AppendLine("</div>");

        sb.AppendLine("<table class=\"tbl\">");
        sb.AppendLine("<tbody>");
        sb.AppendLine($"<tr class=\"grand\"><td>TỔNG CHỨNG CHỈ ĐANG LƯU HÀNH</td><td class=\"r\">{Escape(data.CertificatesFormatted)}</td></tr>");
        sb.AppendLine($"<tr><td>Biến động ròng trong kỳ</td><td class=\"r\" style=\"color:#1A7A4A\">{Escape(data.NetChangePercentFormatted)}</td></tr>");
        sb.AppendLine("<tr><td>Mệnh giá mỗi chứng chỉ</td><td class=\"r\">10.000 VND</td></tr>");
        sb.AppendLine($"<tr><td>Giá đăng ký mua (hôm nay)</td><td class=\"r\">{Escape(data.NavPerCertFormatted)}</td></tr>");
        sb.AppendLine($"<tr><td>Giá mua lại (hôm nay)</td><td class=\"r\">{Escape(data.NavPerCertFormatted)}</td></tr>");
        sb.AppendLine("<tr><td>Chu kỳ thanh toán - đăng ký mua</td><td class=\"r\">T+2</td></tr>");
        sb.AppendLine("<tr><td>Chu kỳ thanh toán - mua lại</td><td class=\"r\">T+3</td></tr>");
        sb.AppendLine("</tbody></table>");
    }

    private static void AppendPerformanceTab(StringBuilder sb, NavReportDataDto data)
    {
        sb.AppendLine("<div class=\"chart-wrap\">");
        sb.AppendLine("  <canvas id=\"perfChart\" role=\"img\" aria-label=\"Biểu đồ đường thể hiện xu hướng NAV trên mỗi chứng chỉ\"></canvas>");
        sb.AppendLine("</div>");

        var changeClass = data.IsPositiveDay ? "perf-pos" : "perf-neg";
        sb.AppendLine("<div style=\"padding:9px 0;border-bottom:0.5px solid var(--color-border-tertiary);font-size:13px;display:flex;justify-content:space-between\"><span>NAV trên mỗi chứng chỉ - hôm nay</span><span class=\"perf-badge " + changeClass + "\">" + Escape(data.NavPerCertFormatted) + "</span></div>");
        sb.AppendLine($"<div style=\"padding:9px 0;border-bottom:0.5px solid var(--color-border-tertiary);font-size:13px;display:flex;justify-content:space-between\"><span>NAV trên mỗi chứng chỉ - ngày trước</span><span class=\"perf-badge perf-neu\">{Escape(data.PriorNavPerCert.ToString("N2"))}</span></div>");
        sb.AppendLine($"<div style=\"padding:9px 0;border-bottom:0.5px solid var(--color-border-tertiary);font-size:13px;display:flex;justify-content:space-between\"><span>Biến động hằng ngày (tuyệt đối)</span><span class=\"perf-badge {changeClass}\">{Escape(data.DayChangeAbsoluteFormatted)}</span></div>");
        sb.AppendLine($"<div style=\"padding:9px 0;border-bottom:0.5px solid var(--color-border-tertiary);font-size:13px;display:flex;justify-content:space-between\"><span>Biến động hằng ngày (%)</span><span class=\"perf-badge {changeClass}\">{Escape(data.DayChangePercentFormatted)}</span></div>");
        sb.AppendLine($"<div style=\"padding:9px 0;font-size:13px;display:flex;justify-content:space-between\"><span>Tổng lợi nhuận từ khi thành lập ({Escape(data.InceptionDate)})</span><span class=\"perf-badge {changeClass}\">{Escape(data.ReturnSinceInceptionFormatted)}</span></div>");
    }

    private static void AppendFooter(StringBuilder sb, NavReportDataDto data)
    {
        sb.AppendLine("<div class=\"footer\">");
        sb.AppendLine($"BẢO MẬT - Chỉ dành cho người nhận được ủy quyền &nbsp;·&nbsp; Thông tư 98/2020/TT-BTC (UBCKNN Việt Nam) &nbsp;·&nbsp; Kiểm toán: {Escape(data.Auditor)} &nbsp;·&nbsp; Lưu ký: {Escape(data.Custodian)} &nbsp;·&nbsp; Nguồn định giá: {Escape(data.PricingSource)}");
        sb.AppendLine("</div>");
    }

    private static void AppendCharts(StringBuilder sb, NavReportDataDto data)
    {
        var assetPct = JsonSerializer.Serialize(data.AssetAllocationChartPct);
        var assetLabels = JsonSerializer.Serialize(data.AssetAllocationLabels);
        var certData = JsonSerializer.Serialize(data.CertChartData);
        var certLabels = JsonSerializer.Serialize(data.CertChartLabels);
        var navValues = JsonSerializer.Serialize(data.NavTrendValues);
        var navDates = JsonSerializer.Serialize(data.NavTrendDates);

        sb.AppendLine(@"
function switchTab(name){
  document.querySelectorAll('.tab').forEach(t=>t.classList.remove('active'));
  document.querySelectorAll('.panel').forEach(p=>p.classList.remove('active'));
  document.querySelector(`[onclick=""switchTab('${name}')""]`).classList.add('active');
  document.getElementById('tab-'+name).classList.add('active');
}");

        // Asset doughnut chart
        sb.AppendLine($@"
new Chart(document.getElementById('assetChart'),{{
  type:'doughnut',
  data:{{
    labels:{assetLabels},
    datasets:[{{data:{assetPct},backgroundColor:['#1E3A5F','#C9A84C','#0F6E56'],borderWidth:2,borderColor:'#fff'}}]
  }},
  options:{{responsive:true,maintainAspectRatio:false,cutout:'65%',plugins:{{legend:{{display:false}}}}}}
}});");

        // Certificate bar chart
        sb.AppendLine($@"
new Chart(document.getElementById('certChart'),{{
  type:'bar',
  data:{{
    labels:{certLabels},
    datasets:[{{data:{certData},backgroundColor:['#1E3A5F','#1A7A4A','#A32D2D','#C9A84C'],borderRadius:4}}]
  }},
  options:{{responsive:true,maintainAspectRatio:false,plugins:{{legend:{{display:false}}}},scales:{{y:{{ticks:{{callback:function(v){{return v>=1e6?(v/1e6).toFixed(1)+'M':v}}}}}},x:{{grid:{{display:false}}}}}}}}
}});");

        // NAV trend line chart
        sb.AppendLine($@"
new Chart(document.getElementById('perfChart'),{{
  type:'line',
  data:{{
    labels:{navDates},
    datasets:[{{label:'NAV/chứng chỉ',data:{navValues},borderColor:'#C9A84C',backgroundColor:'#C9A84C18',borderWidth:2,pointRadius:4,pointBackgroundColor:'#C9A84C',fill:true,tension:.35}}]
  }},
  options:{{responsive:true,maintainAspectRatio:false,plugins:{{legend:{{display:false}}}},scales:{{y:{{ticks:{{callback:function(v){{return v.toLocaleString()}}}}}},x:{{grid:{{display:false}}}}}}}}
}});");
    }

    private static string Escape(string s)
    {
        return System.Net.WebUtility.HtmlEncode(s ?? string.Empty);
    }

    private static string FormatNumber(decimal v)
    {
        return v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
