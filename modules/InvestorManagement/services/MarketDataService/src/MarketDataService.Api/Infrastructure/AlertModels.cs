namespace MarketDataService.Api.Infrastructure;

internal sealed record AlertRule(
    string RuleId,
    string Symbol,
    string Condition,
    decimal Threshold,
    int CooldownSeconds,
    string Severity,
    bool IsActive,
    DateTimeOffset CreatedAt
);

internal sealed record AlertEvent(
    long Id,
    string RuleId,
    string Symbol,
    string Condition,
    decimal Threshold,
    decimal TriggerPrice,
    string Severity,
    DateTimeOffset TriggeredAt,
    Guid IngestId
);

