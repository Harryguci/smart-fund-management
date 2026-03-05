using MassTransit;
using NotificationService.Api.Contracts;

namespace NotificationService.Api.Consumers;

public sealed class MarketAlertTriggeredConsumer : IConsumer<MarketAlertTriggeredEvent>
{
    private readonly ILogger<MarketAlertTriggeredConsumer> _logger;

    public MarketAlertTriggeredConsumer(ILogger<MarketAlertTriggeredConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<MarketAlertTriggeredEvent> context)
    {
        var msg = context.Message;
        _logger.LogInformation(
            "Market alert triggered: RuleId={RuleId} Symbol={Symbol} Condition={Condition} TriggerPrice={Price} Severity={Severity} TriggeredAt={TriggeredAt}",
            msg.RuleId,
            msg.Symbol,
            msg.Condition,
            msg.TriggerPrice,
            msg.Severity,
            msg.TriggeredAt);

        // TODO: send email/SMS/push/in-app to finance admins based on notification preferences.
        return Task.CompletedTask;
    }
}

