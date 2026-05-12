using System.Globalization;
using System.Security.Claims;
using System.Security.Principal;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;
using FundBalanceService.Api.Services;

namespace FundBalanceService.Api;

public static class NavExportEndpoints
{
    public static IEndpointRouteBuilder MapNavExportEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/admin/funds")
            .WithTags("AdminFunds")
            .RequireAuthorization();

        group.MapGet("/{fundId}/nav/export", async (
            string fundId,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            var q = httpContext.Request.Query;
            var format = (q["format"].FirstOrDefault() ?? "pdf").ToLowerInvariant();

            DateTime? fromDate = DateTime.TryParse(q["fromDate"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var fd) ? fd : null;
            DateTime? toDate = DateTime.TryParse(q["toDate"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var td) ? td : null;

            var query = new NavHistoryQueryDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                Page = 1,
                PageSize = 10_000
            };

            var history = await repo.GetNavHistoryAsync(fundId, query, ct);
            if (history.Count == 0)
            {
                return Results.NotFound(new { error = "Không tìm thấy lịch sử NAV cho quỹ và khoảng thời gian đã chọn." });
            }

            var fundName = history[0].FundId;

            if (format == "csv")
            {
                var csv = NavExportCsvRenderer.Render(history);
                return Results.File(csv, "text/csv", $"SmartFund_BaoCaoNAV_{fundId}_{DateTime.UtcNow:yyyyMMdd}.csv");
            }

            if (format == "xlsx" || format == "excel")
            {
                var excelBytes = NavExportExcelRenderer.Render(fundId, fundName, history);
                return Results.File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"SmartFund_BaoCaoNAV_{fundId}_{DateTime.UtcNow:yyyyMMdd}.xlsx");
            }

            if (format == "html")
            {
                var reportData = await repo.GetNavReportDataAsync(fundId, fromDate, toDate, ct);
                var html = NavExportHtmlRenderer.Render(reportData);
                var htmlBytes = System.Text.Encoding.UTF8.GetBytes(html);
                return Results.File(htmlBytes, "text/html; charset=utf-8", $"SmartFund_BaoCaoNAV_{fundId}_{DateTime.UtcNow:yyyyMMdd}.html");
            }

            // mặc định: pdf
            var pdfBytes = NavExportPdfRenderer.Render(fundId, fundName, fromDate, toDate, history);
            return Results.File(pdfBytes, "application/pdf", $"SmartFund_BaoCaoNAV_{fundId}_{DateTime.UtcNow:yyyyMMdd}.pdf");
        })
        .WithName("ExportNavReport");

        return routes;
    }

    private static readonly HashSet<string> AdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "specialist", "FinanceSpecialist", "Backoffice", "Account"
    };

    private static bool IsAdminOrSpecialist(ClaimsPrincipal user)
    {
        if (AdminRoles.Any(role => user.IsInRole(role))) return true;

        foreach (var claim in user.Claims)
        {
            if (claim.Type is ClaimTypes.Role or "role" or "roles")
            {
                if (AdminRoles.Contains(claim.Value)) return true;
            }
        }

        return false;
    }
}
