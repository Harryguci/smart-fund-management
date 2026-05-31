using AuditService.Api.Infrastructure;
using SmartFund.Audit.Contracts;

namespace AuditService.Api;

/// <summary>
/// Machine-to-machine audit ingest when <see cref="Program"/> has a non-empty <c>InternalAudit:ApiKey</c>.
/// Send header <c>X-Internal-Audit-Key</c> matching the configured value. Not registered on the API gateway by default.
/// </summary>
public static class InternalAuditEndpoints
{
    public static IEndpointRouteBuilder MapInternalAuditEndpoints(this IEndpointRouteBuilder routes, string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return routes;

        var group = routes.MapGroup("/api/internal/audit")
            .WithTags("InternalAudit");

        group.MapPost("/log", async (
            HttpContext httpContext,
            IAuditLogRepository repository,
            AuditRecordRequest request,
            CancellationToken ct) =>
        {
            var header = httpContext.Request.Headers[AuditIngestConstants.InternalAuditHeaderName].ToString();
            if (!string.Equals(header, apiKey, StringComparison.Ordinal))
                return Results.Unauthorized();

            var normalized = InternalAuditValidation.Normalize(request);
            var validation = InternalAuditValidation.Validate(normalized);
            if (validation is not null)
                return validation;

            var correlationId = httpContext.Request.Headers[AuditIngestConstants.CorrelationIdHeaderName].ToString();
            if (string.IsNullOrWhiteSpace(correlationId))
                correlationId = Guid.NewGuid().ToString("N");

            httpContext.Response.Headers[AuditIngestConstants.CorrelationIdHeaderName] = correlationId;

            var dto = AuditRecordMapper.ToDto(normalized);
            await repository.CreateAsync(dto, ct);
            return Results.Ok(new { message = "Audit entry recorded." });
        })
        .WithName("CreateInternalAuditEntry");

        return routes;
    }
}
