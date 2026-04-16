using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Services;

public sealed class NotificationDeliveryWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<NotificationDeliveryWorker> _logger;
    private readonly Dictionary<string, IChannelSender> _senders;

    public NotificationDeliveryWorker(
        IServiceProvider serviceProvider,
        IEnumerable<IChannelSender> senders,
        ILogger<NotificationDeliveryWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _senders = senders.ToDictionary(x => x.Channel, x => x, StringComparer.OrdinalIgnoreCase);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
                var pending = await repo.GetPendingDeliveriesAsync(100, stoppingToken);
                foreach (var item in pending)
                {
                    await repo.MarkDeliveryProcessingAsync(item.DeliveryId, stoppingToken);
                    if (!_senders.TryGetValue(item.Channel, out var sender))
                    {
                        await repo.MarkDeliveryFailureAsync(item.DeliveryId, NotificationDeliveryStatus.DeadLettered, "No sender for channel.", null, stoppingToken);
                        continue;
                    }

                    var result = await sender.SendAsync(item, stoppingToken);
                    if (result.Success)
                    {
                        await repo.MarkDeliverySentAsync(item.DeliveryId, result.ProviderMessageId, stoppingToken);
                        continue;
                    }

                    var shouldRetry = result.IsTransient && item.AttemptCount < 3;
                    var nextAttempt = shouldRetry
                        ? DateTimeOffset.UtcNow.AddSeconds(Math.Pow(2, item.AttemptCount + 1) * 30)
                        : (DateTimeOffset?)null;
                    var status = shouldRetry ? NotificationDeliveryStatus.RetryScheduled : NotificationDeliveryStatus.DeadLettered;
                    await repo.MarkDeliveryFailureAsync(item.DeliveryId, status, result.Error ?? "Unknown error", nextAttempt, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed while processing notification delivery batch.");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }
}
