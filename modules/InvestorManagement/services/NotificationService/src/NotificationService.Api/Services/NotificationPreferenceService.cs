namespace NotificationService.Api.Services;

public interface INotificationPreferenceService
{
    Task<bool> IsEnabledAsync(string recipientType, string recipientKey, string channel, string category, CancellationToken ct);
}

public sealed class NotificationPreferenceService : INotificationPreferenceService
{
    public Task<bool> IsEnabledAsync(string recipientType, string recipientKey, string channel, string category, CancellationToken ct)
    {
        // TODO: Back with notification_preferences table reads.
        return Task.FromResult(true);
    }
}
