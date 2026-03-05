namespace NotificationService.Api.Contracts;

public sealed record MarketAlertTriggeredEvent
{
    public string EventType { get; init; } = "market.alert.triggered";
    public string RuleId { get; init; } = default!;
    public string Symbol { get; init; } = default!;
    public string Condition { get; init; } = default!;
    public decimal TriggerPrice { get; init; }
    public DateTimeOffset TriggeredAt { get; init; }
    public string Severity { get; init; } = "medium";
}

