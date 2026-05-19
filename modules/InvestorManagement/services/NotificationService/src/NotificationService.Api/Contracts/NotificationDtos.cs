using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Contracts;

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Body,
    string Category,
    string Severity,
    string SourceEvent,
    string? TargetType,
    string? TargetId,
    string? ActionContext,
    string? DeepLink,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt
);

public sealed record NotificationsListResponse(
    IReadOnlyList<NotificationDto> Items,
    int Limit,
    int Offset
);

public sealed record NotificationUnreadCountResponse(int UnreadCount);

public static class NotificationDtoMapper
{
    public static NotificationDto ToDto(this NotificationReadModel model)
    {
        var (targetType, targetId, actionContext, deepLink) = NotificationDeepLinkResolver.Resolve(
            model.SourceEvent,
            model.SourceCorrelationId,
            model.VariablesJson);

        return new NotificationDto(
            model.Id,
            model.Title,
            model.Body,
            model.Category,
            model.Severity,
            model.SourceEvent,
            targetType,
            targetId,
            actionContext,
            deepLink,
            model.CreatedAt,
            model.ReadAt);
    }
}
