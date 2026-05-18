using System.Security.Claims;
using System.IO.Compression;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;

namespace FundBalanceService.Api;

public static class ReportManagementEndpoints
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf",
        ".xlsx",
        ".html",
        ".csv"
    };

    private static readonly HashSet<string> AdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "specialist", "FinanceSpecialist", "Backoffice", "Account"
    };

    public static IEndpointRouteBuilder MapReportManagementEndpoints(this IEndpointRouteBuilder routes)
    {
        var adminGroup = routes.MapGroup("/api/admin/funds/report-library")
            .WithTags("AdminReports")
            .RequireAuthorization();

        adminGroup.MapPost("/", async (
            HttpRequest request,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            if (!request.HasFormContentType)
            {
                return Results.BadRequest(new { error = "Multipart form-data is required." });
            }

            var form = await request.ReadFormAsync(ct);
            var reportType = form["reportType"].ToString().Trim();
            var title = form["title"].ToString().Trim();
            var summary = form["summary"].ToString().Trim();
            var files = form.Files;

            if (string.IsNullOrWhiteSpace(reportType))
            {
                return Results.BadRequest(new { error = "Report type is required." });
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                return Results.BadRequest(new { error = "Report title is required." });
            }

            if (files.Count == 0)
            {
                return Results.BadRequest(new { error = "At least one attachment is required." });
            }

            var attachments = new List<CreateManagedReportAttachmentDto>(files.Count);

            foreach (var file in files)
            {
                var normalizedFileName = Path.GetFileName(file.FileName);
                var extension = Path.GetExtension(normalizedFileName);
                if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
                {
                    return Results.BadRequest(new
                    {
                        error = $"Unsupported attachment type '{extension}'. Allowed: pdf, html, xlsx, csv."
                    });
                }

                if (file.Length <= 0)
                {
                    return Results.BadRequest(new { error = $"Attachment '{normalizedFileName}' is empty." });
                }

                await using var stream = file.OpenReadStream();
                using var memory = new MemoryStream();
                await stream.CopyToAsync(memory, ct);

                attachments.Add(new CreateManagedReportAttachmentDto
                {
                    FileName = normalizedFileName,
                    ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                        ? GuessContentType(extension)
                        : file.ContentType,
                    FileBytes = memory.ToArray()
                });
            }

            var created = await repo.CreateManagedReportAsync(
                new CreateManagedReportRequestDto
                {
                    ReportType = reportType,
                    Title = title,
                    Summary = string.IsNullOrWhiteSpace(summary) ? null : summary,
                    Attachments = attachments
                },
                GetUserId(httpContext.User),
                ct);

            return Results.Created($"/api/admin/funds/report-library/{created.Id}", created);
        }).WithName("CreateManagedReport");

        adminGroup.MapGet("/", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            string? reportType,
            string? status,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var reports = await repo.GetManagedReportsListAsync(reportType, status, page, pageSize, publishedOnly: false, ct);
            return Results.Ok(reports);
        }).WithName("ListManagedReports");

        adminGroup.MapGet("/{id:guid}", async (
            Guid id,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var report = await repo.GetManagedReportByIdAsync(id, publishedOnly: false, ct);
            return report is null ? Results.NotFound() : Results.Ok(report);
        }).WithName("GetManagedReport");

        adminGroup.MapPost("/{id:guid}/publish", async (
            Guid id,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var report = await repo.PublishManagedReportAsync(id, GetUserId(httpContext.User), ct);
            return report is null ? Results.NotFound() : Results.Ok(report);
        }).WithName("PublishManagedReport");

        adminGroup.MapGet("/{id:guid}/attachments/{attachmentId:guid}/view", async (
            Guid id,
            Guid attachmentId,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            return await BuildAttachmentPreviewResponseAsync(repo, id, attachmentId, publishedOnly: false, ct);
        }).WithName("ViewManagedReportAttachment");

        adminGroup.MapGet("/{id:guid}/attachments/{attachmentId:guid}/download", async (
            Guid id,
            Guid attachmentId,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            return await BuildAttachmentDownloadResponseAsync(repo, id, attachmentId, publishedOnly: false, ct);
        }).WithName("DownloadManagedReportAttachment");

        adminGroup.MapGet("/{id:guid}/download", async (
            Guid id,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            return await BuildManagedReportArchiveResponseAsync(repo, id, publishedOnly: false, ct);
        }).WithName("DownloadManagedReport");

        MapInvestorGroup(routes, "/api/funds/reports");
        MapInvestorGroup(routes, "/api/investor/reports");

        return routes;
    }

    private static void MapInvestorGroup(IEndpointRouteBuilder routes, string pathPrefix)
    {
        var investorGroup = routes.MapGroup(pathPrefix)
            .WithTags("InvestorReports")
            .RequireAuthorization();

        investorGroup.MapGet("/", async (
            IFundReadRepository repo,
            string? reportType,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default) =>
        {
            var reports = await repo.GetManagedReportsListAsync(reportType, "Published", page, pageSize, publishedOnly: true, ct);
            return Results.Ok(reports);
        }).WithName($"InvestorListManagedReports-{pathPrefix}");

        investorGroup.MapGet("/{id:guid}", async (
            Guid id,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var report = await repo.GetManagedReportByIdAsync(id, publishedOnly: true, ct);
            return report is null ? Results.NotFound() : Results.Ok(report);
        }).WithName($"InvestorGetManagedReport-{pathPrefix}");

        investorGroup.MapGet("/{id:guid}/attachments/{attachmentId:guid}/view", async (
            Guid id,
            Guid attachmentId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            return await BuildAttachmentPreviewResponseAsync(repo, id, attachmentId, publishedOnly: true, ct);
        }).WithName($"InvestorViewManagedReportAttachment-{pathPrefix}");

        investorGroup.MapGet("/{id:guid}/attachments/{attachmentId:guid}/download", async (
            Guid id,
            Guid attachmentId,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            return await BuildAttachmentDownloadResponseAsync(repo, id, attachmentId, publishedOnly: true, ct);
        }).WithName($"InvestorDownloadManagedReportAttachment-{pathPrefix}");

        investorGroup.MapGet("/{id:guid}/download", async (
            Guid id,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            return await BuildManagedReportArchiveResponseAsync(repo, id, publishedOnly: true, ct);
        }).WithName($"InvestorDownloadManagedReport-{pathPrefix}");
    }

    private static async Task<IResult> BuildAttachmentPreviewResponseAsync(
        IFundReadRepository repo,
        Guid reportId,
        Guid attachmentId,
        bool publishedOnly,
        CancellationToken ct)
    {
        var attachment = await repo.GetManagedReportAttachmentAsync(reportId, attachmentId, publishedOnly, ct);
        if (attachment is null)
        {
            return Results.NotFound();
        }

        if (!attachment.CanPreview)
        {
            return Results.BadRequest(new { error = "Preview is only supported for PDF and HTML attachments." });
        }

        return Results.File(attachment.FileBytes, attachment.ContentType);
    }

    private static async Task<IResult> BuildAttachmentDownloadResponseAsync(
        IFundReadRepository repo,
        Guid reportId,
        Guid attachmentId,
        bool publishedOnly,
        CancellationToken ct)
    {
        var attachment = await repo.GetManagedReportAttachmentAsync(reportId, attachmentId, publishedOnly, ct);
        return attachment is null
            ? Results.NotFound()
            : Results.File(attachment.FileBytes, attachment.ContentType, attachment.FileName);
    }

    private static async Task<IResult> BuildManagedReportArchiveResponseAsync(
        IFundReadRepository repo,
        Guid reportId,
        bool publishedOnly,
        CancellationToken ct)
    {
        var report = await repo.GetManagedReportByIdAsync(reportId, publishedOnly, ct);
        if (report is null)
        {
            return Results.NotFound();
        }

        await using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var attachmentMeta in report.Attachments)
            {
                var attachment = await repo.GetManagedReportAttachmentAsync(report.Id, attachmentMeta.Id, publishedOnly, ct);
                if (attachment is null)
                {
                    continue;
                }

                var entry = archive.CreateEntry(GetUniqueEntryName(usedNames, attachment.FileName), CompressionLevel.Fastest);
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(attachment.FileBytes, ct);
            }
        }

        stream.Position = 0;
        return Results.File(
            stream.ToArray(),
            "application/zip",
            $"{BuildManagedReportFileSlug(report.ReportType, report.Title)}.zip");
    }

    private static string GuessContentType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".html" => "text/html; charset=utf-8",
            ".csv" => "text/csv; charset=utf-8",
            _ => "application/octet-stream"
        };
    }

    private static string BuildManagedReportFileSlug(string reportType, string title)
    {
        var source = $"{reportType}-{title}".Trim();
        var chars = source
            .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-')
            .ToArray();
        var slug = string.Join("-", new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(slug) ? "report-package" : slug;
    }

    private static string GetUniqueEntryName(HashSet<string> usedNames, string fileName)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var candidate = Path.GetFileName(fileName);
        var index = 1;

        while (!usedNames.Add(candidate))
        {
            candidate = $"{baseName} ({index++}){extension}";
        }

        return candidate;
    }

    private static Guid GetUserId(ClaimsPrincipal user)
    {
        var sub = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? user.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }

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
