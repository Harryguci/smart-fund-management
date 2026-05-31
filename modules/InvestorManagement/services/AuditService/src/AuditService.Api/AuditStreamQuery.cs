using System.Globalization;
using System.Security.Claims;
using AuditService.Api.Contracts;
using Microsoft.AspNetCore.Http;

namespace AuditService.Api;

public static class AuditStreamQuery
{
    public const int DefaultLimit = 200;
    public const int MaxLimit = 500;
    private const string DateOnlyFormat = "yyyy-MM-dd";

    public static AuditStreamFiltersDto Parse(IQueryCollection query)
    {
        DateTimeOffset? ParseInstant(string? value, bool inclusiveEndOfDay)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            var trimmed = value.Trim();

            if (DateOnly.TryParseExact(trimmed, DateOnlyFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateOnly))
            {
                var utc = DateTime.SpecifyKind(dateOnly.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
                return inclusiveEndOfDay
                    ? new DateTimeOffset(utc).AddDays(1).AddTicks(-1)
                    : new DateTimeOffset(utc);
            }

            return DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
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

        int? ParseLimit(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) || n <= 0)
                return null;
            return Math.Min(n, MaxLimit);
        }

        int? ParseOffset(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) || n < 0)
                return null;
            return n;
        }

        var limit = ParseLimit(query["limit"]);
        var offset = ParseOffset(query["offset"]);

        return new AuditStreamFiltersDto
        {
            FromDate = ParseInstant(query["fromDate"], inclusiveEndOfDay: false),
            ToDate = ParseInstant(query["toDate"], inclusiveEndOfDay: true),
            Actor = Normalize(query["actor"]),
            UserId = Normalize(query["userId"]),
            Action = Normalize(query["action"]),
            EntityType = ParseEntityType(query["entityType"]),
            EntityId = Normalize(query["entityId"]),
            Result = Normalize(query["result"]),
            Limit = limit,
            Offset = offset
        };
    }

    public static CreateAuditEntryRequestDto MergeActorFromClaims(
        CreateAuditEntryRequestDto body,
        ClaimsPrincipal user)
    {
        var claimUserId = AuditActor.GetUserId(user);
        if (string.IsNullOrWhiteSpace(claimUserId))
            return body;

        var claimName = AuditActor.GetUserName(user);
        return body with
        {
            UserId = claimUserId.Trim(),
            UserName = !string.IsNullOrWhiteSpace(claimName) ? claimName.Trim() : Normalize(body.UserName)
        };
    }

    public static CreateAuditEntryRequestDto Normalize(CreateAuditEntryRequestDto body) => body with
    {
        UserId = body.UserId.Trim(),
        UserName = Normalize(body.UserName),
        Action = body.Action.Trim(),
        EntityId = body.EntityId.Trim(),
        EntityDisplay = Normalize(body.EntityDisplay),
        Details = Normalize(body.Details),
        Result = Normalize(body.Result)
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
