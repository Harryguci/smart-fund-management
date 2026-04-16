using System.Collections.Concurrent;

namespace NotificationService.Api.Services;

public interface INotificationRateLimitService
{
    Task<bool> AllowAsync(string recipientType, string recipientKey, string channel, CancellationToken ct);
}

public sealed class NotificationRateLimitService : INotificationRateLimitService
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastSeen = new();
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(1);

    public Task<bool> AllowAsync(string recipientType, string recipientKey, string channel, CancellationToken ct)
    {
        var key = $"{recipientType}:{recipientKey}:{channel}".ToLowerInvariant();
        var now = DateTimeOffset.UtcNow;
        var accepted = false;
        _lastSeen.AddOrUpdate(
            key,
            _ =>
            {
                accepted = true;
                return now;
            },
            (_, existing) =>
            {
                if (now - existing >= Window)
                {
                    accepted = true;
                    return now;
                }
                return existing;
            });
        return Task.FromResult(accepted);
    }
}
