using System.Globalization;
using ComplianceService.Api.Contracts;
using ComplianceService.Api.Infrastructure;
using SmartFund.Audit.Contracts;

namespace ComplianceService.Api;

public static class AdminComplianceEndpoints
{
    public static IEndpointRouteBuilder MapAdminComplianceEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/admin/compliance")
            .WithTags("AdminCompliance")
            .RequireAuthorization();

        group.MapGet("/breaches", async (
            HttpContext httpContext,
            IComplianceBreachRepository repository,
            CancellationToken ct) =>
        {
            var filters = BindFilters(httpContext.Request.Query);
            var breaches = await repository.GetBreachesAsync(filters, ct);
            return Results.Ok(breaches);
        })
        .WithName("GetAdminComplianceBreaches");

        group.MapPost("/breaches/{breachId:guid}/actions", async (
            Guid breachId,
            ComplianceActionRequestDto request,
            HttpContext httpContext,
            IComplianceBreachRepository repository,
            IComplianceAuditRecorder auditRecorder,
            CancellationToken ct) =>
        {
            var userId = httpContext.User.FindFirst("sub")?.Value
                         ?? httpContext.User.Identity?.Name
                         ?? "unknown";
            var userName = httpContext.User.FindFirst("name")?.Value
                           ?? httpContext.User.FindFirst("preferred_username")?.Value;
            var correlationId = httpContext.Request.Headers[AuditIngestConstants.CorrelationIdHeaderName].ToString();

            await repository.ApplyActionAsync(breachId, request, userId, ct);

            await auditRecorder.RecordBreachActionAsync(
                breachId,
                request,
                userId,
                userName,
                string.IsNullOrWhiteSpace(correlationId) ? null : correlationId,
                ct);

            return Results.NoContent();
        })
        .WithName("PostAdminComplianceBreachAction");

        return routes;
    }

    private static ComplianceBreachFiltersDto BindFilters(IQueryCollection query)
    {
        ComplianceBreachStatusDto? ParseStatus(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<ComplianceBreachStatusDto>(value, true, out var status)
                ? status
                : null;
        }

        ComplianceSeverityDto? ParseSeverity(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<ComplianceSeverityDto>(value, true, out var sev)
                ? sev
                : null;
        }

        return new ComplianceBreachFiltersDto
        {
            Status = ParseStatus(query["status"]),
            Severity = ParseSeverity(query["severity"]),
            FundId = query["fundId"],
            RuleCode = query["ruleCode"]
        };
    }
}

