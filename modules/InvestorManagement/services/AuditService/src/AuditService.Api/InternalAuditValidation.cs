using SmartFund.Audit.Contracts;

namespace AuditService.Api;

public static class InternalAuditValidation
{
    public static IResult? Validate(AuditRecordRequest? request)
    {
        if (request is null)
            return Results.BadRequest(new { error = "Request body is required." });

        var normalized = Normalize(request);

        if (string.IsNullOrWhiteSpace(normalized.UserId))
            return Results.BadRequest(new { error = "userId is required." });

        if (string.IsNullOrWhiteSpace(normalized.Action))
            return Results.BadRequest(new { error = "action is required." });

        if (string.IsNullOrWhiteSpace(normalized.EntityId))
            return Results.BadRequest(new { error = "entityId is required." });

        return null;
    }

    public static AuditRecordRequest Normalize(AuditRecordRequest request) => request with
    {
        UserId = request.UserId.Trim(),
        UserName = Normalize(request.UserName),
        Action = request.Action.Trim(),
        EntityId = request.EntityId.Trim(),
        EntityDisplay = Normalize(request.EntityDisplay),
        Details = Normalize(request.Details),
        Result = Normalize(request.Result)
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
