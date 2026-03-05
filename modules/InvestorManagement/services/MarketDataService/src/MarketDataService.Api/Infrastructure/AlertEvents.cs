namespace MarketDataService.Api.Infrastructure;

internal sealed record MarketAlertTriggeredEvent
{
    public string EventType { get; init; } = "market.alert.triggered";
    public string RuleId { get; init; } = default!;
    public string Symbol { get; init; } = default!;
    public string Condition { get; init; } = default!; // e.g. "price_gt", "price_lt"
    public decimal TriggerPrice { get; init; }
    public DateTimeOffset TriggeredAt { get; init; }
    public string Severity { get; init; } = "medium";
}

