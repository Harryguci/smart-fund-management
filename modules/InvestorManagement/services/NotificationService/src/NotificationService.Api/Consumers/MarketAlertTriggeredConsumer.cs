using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class MarketAlertTriggeredConsumer : IConsumer<MarketAlertTriggeredEvent>
{
    private readonly ILogger<MarketAlertTriggeredConsumer> _logger;
    private readonly INotificationOrchestrator _orchestrator;
    private static readonly string[] FinanceRoles = ["FinanceSpecialist", "Backoffice", "Admin"];

    public MarketAlertTriggeredConsumer(
        ILogger<MarketAlertTriggeredConsumer> logger,
        INotificationOrchestrator orchestrator)
    {
        _logger = logger;
        _orchestrator = orchestrator;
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

        foreach (var role in FinanceRoles)
        {
            await _orchestrator.EnqueueAsync(new SendNotificationCommand
            {
                RecipientType = NotificationRecipientType.Role,
                RecipientKey = role,
                Channels = [NotificationChannel.InApp, NotificationChannel.Email],
                Title = title,
                Body = body,
                Category = "MarketAlert",
                Severity = msg.Severity,
                SourceEvent = msg.EventType,
                SourceCorrelationId = correlationId
            }, context.CancellationToken);
        }
    }
}

