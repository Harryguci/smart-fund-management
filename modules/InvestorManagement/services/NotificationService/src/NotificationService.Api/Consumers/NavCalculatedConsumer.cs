using MassTransit;
using SmartFund.Notification.Contracts.Events;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class NavCalculatedConsumer : IConsumer<NavCalculatedEvent>
{
    private readonly INavCalculatedNotificationHandler _handler;

    public NavCalculatedConsumer(INavCalculatedNotificationHandler handler)
    {
        _handler = handler;
    }

    public Task Consume(ConsumeContext<NavCalculatedEvent> context) =>
        _handler.HandleAsync(context.Message, context.CancellationToken);
}
