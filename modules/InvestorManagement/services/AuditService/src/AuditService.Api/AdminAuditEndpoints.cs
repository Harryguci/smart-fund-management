using AuditService.Api.Contracts;
using AuditService.Api.Infrastructure;

namespace AuditService.Api;

public static class AdminAuditEndpoints
{
    public static IEndpointRouteBuilder MapAdminAuditEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/audit")
            .WithTags("AdminAudit")
            .RequireAuthorization("FinanceAdminOnly");

        group.MapGet("/stream", async (
            HttpContext httpContext,
            IAuditLogRepository repository,
            CancellationToken ct) =>
        {
            var filters = AuditStreamQuery.Parse(httpContext.Request.Query);
            var entries = await repository.QueryAsync(filters, ct);
            return Results.Ok(entries);
        })
        .WithName("GetAdminAuditStream");

        group.MapPost("/log", async (
            HttpContext httpContext,
            IAuditLogRepository repository,
            CreateAuditEntryRequestDto request,
            CancellationToken ct) =>
        {
            var body = AuditStreamQuery.Normalize(AuditStreamQuery.MergeActorFromClaims(request, httpContext.User));
            var validation = AdminAuditValidation.Validate(body);
            if (validation is not null)
                return validation;

            await repository.CreateAsync(body, ct);
            return Results.Ok(new { message = "Audit entry recorded." });
        })
        .WithName("CreateAdminAuditEntry");

        return routes;
    }
}
