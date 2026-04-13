using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Contracts;

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Body,
    string Category,
    string Severity,
    string SourceEvent,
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
        => new(
            model.Id,
            model.Title,
            model.Body,
            model.Category,
            model.Severity,
            model.SourceEvent,
            model.CreatedAt,
            model.ReadAt);
}
