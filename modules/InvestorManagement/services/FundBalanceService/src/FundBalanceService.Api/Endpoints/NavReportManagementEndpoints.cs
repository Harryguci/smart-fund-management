using System.Security.Claims;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;

namespace FundBalanceService.Api;

public static class NavReportManagementEndpoints
{
    public static IEndpointRouteBuilder MapNavReportManagementEndpoints(this IEndpointRouteBuilder routes)
    {
        var adminGroup = routes.MapGroup("/api/admin/funds/reports")
            .WithTags("AdminFunds")
            .RequireAuthorization();

        // Create draft report
        adminGroup.MapPost("/", async (
            CreateNavReportRequestDto request,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var userId = GetUserId(httpContext.User);
            var report = await repo.CreateNavReportAsync(request, userId, ct);
            return Results.Created($"/api/admin/funds/reports/{report.Id}", report);
        }).WithName("CreateNavReport");

        // List reports
        adminGroup.MapGet("/", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            string? fundId,
            string? status,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var list = await repo.GetNavReportsListAsync(fundId, status, page, pageSize, ct);
            return Results.Ok(list);
        }).WithName("ListNavReports");

        // Get report detail
        adminGroup.MapGet("/{id:guid}", async (
            Guid id,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var report = await repo.GetNavReportByIdAsync(id, ct);
            return report is null ? Results.NotFound() : Results.Ok(report);
        }).WithName("GetNavReport");

        // Download report
        adminGroup.MapGet("/{id:guid}/download", async (
            Guid id,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var report = await repo.GetNavReportByIdAsync(id, ct);
            if (report?.FileBytes is null) return Results.NotFound();

            var filename = $"SmartFund_NAV_{report.FundId}_{report.CreatedAtUtc:yyyyMMdd}.{report.Format}";
            return Results.File(report.FileBytes, report.ContentType ?? "application/octet-stream", filename);
        }).WithName("DownloadNavReport");

        // Publish report
        adminGroup.MapPut("/{id:guid}/publish", async (
            Guid id,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var userId = GetUserId(httpContext.User);
            var published = await repo.PublishNavReportAsync(id, userId, ct);
            return published is null ? Results.NotFound() : Results.Ok(published);
        }).WithName("PublishNavReport");

        // ─── Investor endpoints ───
        var investorGroup = routes.MapGroup("/api/investor/nav/reports")
            .WithTags("InvestorNav")
            .RequireAuthorization();

        // List published reports for investor's funds
        investorGroup.MapGet("/", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            string? fundId,
            CancellationToken ct) =>
        {
            // future: filter by investor's subscribed funds
            var list = await repo.GetNavReportsListAsync(fundId, "Published", 1, 50, ct);
            return Results.Ok(list);
        }).WithName("InvestorListNavReports");

        // Download published report (investor)
        investorGroup.MapGet("/{id:guid}/download", async (
            Guid id,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var report = await repo.GetNavReportByIdAsync(id, ct);
            if (report is null || report.Status != "Published") return Results.NotFound();

            var filename = $"SmartFund_NAV_{report.FundId}_{report.CreatedAtUtc:yyyyMMdd}.{report.Format}";
            return Results.File(report.FileBytes!, report.ContentType ?? "application/octet-stream", filename);
        }).WithName("InvestorDownloadNavReport");

        return routes;
    }

    private static Guid GetUserId(ClaimsPrincipal user)
    {
        var sub = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? user.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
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