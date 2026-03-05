namespace MarketDataService.Api.Infrastructure;

internal sealed class AlertRule
{
    public string RuleId { get; init; } = "";
    public string Symbol { get; init; } = "";
    public string Condition { get; init; } = "";
    public decimal Threshold { get; init; }
    public int CooldownSeconds { get; init; }
    public string Severity { get; init; } = "";
    public bool IsActive { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

internal sealed class AlertEvent
{
    public long Id { get; init; }
    public string RuleId { get; init; } = "";
    public string Symbol { get; init; } = "";
    public string Condition { get; init; } = "";
    public decimal Threshold { get; init; }
    public decimal TriggerPrice { get; init; }
    public string Severity { get; init; } = "";
    public DateTimeOffset TriggeredAt { get; init; }
    public Guid IngestId { get; init; }
}

