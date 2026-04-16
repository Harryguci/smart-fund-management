namespace NotificationService.Api.Infrastructure;

public interface INotificationRepository
{
    Task UpsertAsync(NotificationCreateModel model, CancellationToken ct);
    Task<IReadOnlyList<PendingDeliveryModel>> GetPendingDeliveriesAsync(int take, CancellationToken ct);
    Task MarkDeliveryProcessingAsync(Guid deliveryId, CancellationToken ct);
    Task MarkDeliverySentAsync(Guid deliveryId, string providerMessageId, CancellationToken ct);
    Task MarkDeliveryFailureAsync(Guid deliveryId, string status, string reason, DateTimeOffset? nextAttemptAt, CancellationToken ct);
    Task<IReadOnlyList<NotificationReadModel>> GetForUserAsync(Guid userId, IReadOnlyCollection<string> roles, bool unreadOnly, int limit, int offset, CancellationToken ct);
    Task<int> GetUnreadCountAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct);
    Task<bool> MarkReadAsync(Guid notificationId, Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct);
    Task<int> MarkAllReadAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct);
}
