using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class MarketAlertTriggeredConsumer : IConsumer<MarketAlertTriggeredEvent>
{
    private readonly ILogger<MarketAlertTriggeredConsumer> _logger;
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public MarketAlertTriggeredConsumer(
        ILogger<MarketAlertTriggeredConsumer> logger,
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _logger = logger;
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<MarketAlertTriggeredEvent> context)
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

        var title = $"Market alert: {msg.Symbol}";
        var body = $"{msg.Symbol} met condition '{msg.Condition}' at {msg.TriggerPrice}. Severity: {msg.Severity}.";
        var correlationId = $"{msg.RuleId}:{msg.TriggeredAt:O}";

        await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = title,
                Body = body,
                Category = "MarketAlert",
                Severity = msg.Severity,
                SourceEvent = msg.EventType,
                SourceCorrelationId = correlationId
            },
            context.CancellationToken);
    }
}
