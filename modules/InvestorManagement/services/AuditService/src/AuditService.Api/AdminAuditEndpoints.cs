using System.Globalization;
using AuditService.Api.Contracts;
using AuditService.Api.Infrastructure;

namespace AuditService.Api;

public static class AdminAuditEndpoints
{
    public static IEndpointRouteBuilder MapAdminAuditEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/audit")
            .WithTags("AdminAudit")
            .RequireAuthorization();

        group.MapGet("/stream", async (
            HttpContext httpContext,
            IAuditLogRepository repository,
            CancellationToken ct) =>
        {
            var filters = BindFilters(httpContext.Request.Query);
            var entries = await repository.QueryAsync(filters, ct);
            return Results.Ok(entries);
        })
        .WithName("GetAdminAuditStream");

        group.MapPost("/log", async (
            IAuditLogRepository repository,
            CreateAuditEntryRequestDto request,
            CancellationToken ct) =>
        {
            await repository.CreateAsync(request, ct);
            return Results.Ok(new { message = "Audit entry recorded." });
        })
        .WithName("CreateAdminAuditEntry");

        return routes;
    }

    private static AuditStreamFiltersDto BindFilters(IQueryCollection query)
    {
        DateTimeOffset? ParseInstant(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
                ? dt
                : null;
        }

        AuditEntityTypeDto? ParseEntityType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<AuditEntityTypeDto>(value, true, out var et)
                ? et
                : null;
        }

        return new AuditStreamFiltersDto
        {
            FromDate = ParseInstant(query["fromDate"]),
            ToDate = ParseInstant(query["toDate"]),
            UserId = query["userId"],
            Action = query["action"],
            EntityType = ParseEntityType(query["entityType"]),
            EntityId = query["entityId"]
        };
    }
}

