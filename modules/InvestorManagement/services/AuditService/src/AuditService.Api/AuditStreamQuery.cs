using System.Globalization;
using System.Security.Claims;
using AuditService.Api.Contracts;
using Microsoft.AspNetCore.Http;

namespace AuditService.Api;

public static class AuditStreamQuery
{
    public const int DefaultLimit = 200;
    public const int MaxLimit = 500;

    public static AuditStreamFiltersDto Parse(IQueryCollection query)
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
            FromDate = ParseInstant(query["fromDate"]),
            ToDate = ParseInstant(query["toDate"]),
            UserId = query["userId"],
            Action = query["action"],
            EntityType = ParseEntityType(query["entityType"]),
            EntityId = query["entityId"],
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
            UserId = claimUserId,
            UserName = !string.IsNullOrWhiteSpace(claimName) ? claimName : body.UserName
        };
    }
}
