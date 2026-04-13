using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class MarketAlertTriggeredConsumer : IConsumer<MarketAlertTriggeredEvent>
{
    private readonly ILogger<MarketAlertTriggeredConsumer> _logger;
    private readonly INotificationIngestionService _ingestion;
    private static readonly string[] FinanceRoles = ["FinanceSpecialist", "Backoffice", "Admin"];

    public MarketAlertTriggeredConsumer(
        ILogger<MarketAlertTriggeredConsumer> logger,
        INotificationIngestionService ingestion)
    {
        _logger = logger;
        _ingestion = ingestion;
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

        await _ingestion.StoreForRolesAsync(
            FinanceRoles,
            title,
            body,
            category: "MarketAlert",
            severity: msg.Severity,
            sourceEvent: msg.EventType,
            sourceCorrelationId: correlationId,
            createdAt: msg.TriggeredAt,
            context.CancellationToken);
    }
}

