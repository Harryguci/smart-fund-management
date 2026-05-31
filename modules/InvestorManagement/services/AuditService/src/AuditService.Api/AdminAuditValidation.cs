using AuditService.Api.Contracts;

namespace AuditService.Api;

public static class AdminAuditValidation
{
    public static IResult? Validate(CreateAuditEntryRequestDto? request)
    {
        if (request is null)
            return Results.BadRequest(new { error = "Request body is required." });

        if (string.IsNullOrWhiteSpace(request.UserId))
            return Results.BadRequest(new { error = "userId is required." });

        if (string.IsNullOrWhiteSpace(request.Action))
            return Results.BadRequest(new { error = "action is required." });

        if (string.IsNullOrWhiteSpace(request.EntityId))
            return Results.BadRequest(new { error = "entityId is required." });

        return null;
    }
}
