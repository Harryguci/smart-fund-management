using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Services;

public sealed record ChannelSendResult(bool Success, bool IsTransient, string ProviderMessageId, string? Error);

public interface IChannelSender
{
    string Channel { get; }
    Task<ChannelSendResult> SendAsync(PendingDeliveryModel model, CancellationToken ct);
}

internal sealed class MockEmailSender : IChannelSender
{
    public string Channel => NotificationChannel.Email;
    public Task<ChannelSendResult> SendAsync(PendingDeliveryModel model, CancellationToken ct)
        => Task.FromResult(new ChannelSendResult(true, false, $"mock-email-{model.DeliveryId:N}", null));
}

internal sealed class MockSmsSender : IChannelSender
{
    public string Channel => NotificationChannel.Sms;
    public Task<ChannelSendResult> SendAsync(PendingDeliveryModel model, CancellationToken ct)
        => Task.FromResult(new ChannelSendResult(true, false, $"mock-sms-{model.DeliveryId:N}", null));
}

internal sealed class MockPushSender : IChannelSender
{
    public string Channel => NotificationChannel.Push;
    public Task<ChannelSendResult> SendAsync(PendingDeliveryModel model, CancellationToken ct)
        => Task.FromResult(new ChannelSendResult(true, false, $"mock-push-{model.DeliveryId:N}", null));
}
