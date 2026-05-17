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

        adminGroup.MapGet("/{id:guid}/view", async (
            Guid id,
            string format,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            return await BuildReportViewResponseAsync(repo, id, format, ct);
        }).WithName("ViewNavReport");

        adminGroup.MapGet("/{id:guid}/download", async (
            Guid id,
            string? format,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            return await BuildReportDownloadResponseAsync(repo, id, format, ct);
        }).WithName("DownloadNavReport");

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

        MapInvestorGroup(routes, "/api/funds/nav/reports");
        MapInvestorGroup(routes, "/api/investor/nav/reports");

        return routes;
    }

    private static void MapInvestorGroup(IEndpointRouteBuilder routes, string pathPrefix)
    {
        var investorGroup = routes.MapGroup(pathPrefix)
            .WithTags("InvestorNav")
            .RequireAuthorization();

        investorGroup.MapGet("/", async (
            IFundReadRepository repo,
            string? fundId,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default) =>
        {
            var list = await repo.GetNavReportsListAsync(fundId, "Published", page, pageSize, ct);
            return Results.Ok(list);
        }).WithName($"InvestorListNavReports-{pathPrefix}");

        investorGroup.MapGet("/{id:guid}", async (
            Guid id,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var report = await repo.GetNavReportByIdAsync(id, ct);
            return report is null || report.Status != "Published" ? Results.NotFound() : Results.Ok(report);
        }).WithName($"InvestorGetNavReport-{pathPrefix}");

        investorGroup.MapGet("/{id:guid}/view", async (
            Guid id,
            string format,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var report = await repo.GetNavReportByIdAsync(id, ct);
            if (report is null || report.Status != "Published")
            {
                return Results.NotFound();
            }

            return await BuildReportViewResponseAsync(repo, id, format, ct);
        }).WithName($"InvestorViewNavReport-{pathPrefix}");

        investorGroup.MapGet("/{id:guid}/download", async (
            Guid id,
            string? format,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var report = await repo.GetNavReportByIdAsync(id, ct);
            if (report is null || report.Status != "Published")
            {
                return Results.NotFound();
            }

            return await BuildReportDownloadResponseAsync(repo, id, format, ct);
        }).WithName($"InvestorDownloadNavReport-{pathPrefix}");
    }

    private static async Task<IResult> BuildReportViewResponseAsync(
        IFundReadRepository repo,
        Guid reportId,
        string format,
        CancellationToken ct)
    {
        var normalizedFormat = NormalizeArtifactFormat(format);
        var artifact = await repo.GetNavReportArtifactAsync(reportId, normalizedFormat, ct);
        if (artifact is null)
        {
            return Results.NotFound();
        }

        if (normalizedFormat == "xlsx")
        {
            return artifact.SpreadsheetPreview is null
                ? Results.NotFound()
                : Results.Ok(artifact.SpreadsheetPreview);
        }

        return Results.File(artifact.FileBytes, artifact.ContentType);
    }

    private static async Task<IResult> BuildReportDownloadResponseAsync(
        IFundReadRepository repo,
        Guid reportId,
        string? format,
        CancellationToken ct)
    {
        var report = await repo.GetNavReportByIdAsync(reportId, ct);
        if (report is null)
        {
            return Results.NotFound();
        }

        var selectedFormat = NormalizeArtifactFormat(format ?? report.AvailableFormats.FirstOrDefault() ?? report.Format);
        var artifact = await repo.GetNavReportArtifactAsync(reportId, selectedFormat, ct);
        if (artifact is null)
        {
            return Results.NotFound();
        }

        var filename = $"SmartFund_NAV_{report.FundId}_{report.CreatedAtUtc:yyyyMMdd}.{selectedFormat}";
        return Results.File(artifact.FileBytes, artifact.ContentType, filename);
    }

    private static string NormalizeArtifactFormat(string format)
    {
        var normalized = format.Trim().ToLowerInvariant();
        return normalized switch
        {
            "excel" => "xlsx",
            _ => normalized,
        };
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
