namespace MarketDataService.Api.Infrastructure;

internal interface IAlertRepository
{
    Task<IReadOnlyList<AlertRule>> GetAlertRulesAsync(string? symbol, CancellationToken ct);

    Task<IReadOnlyList<AlertRule>> GetActiveRulesForSymbolAsync(string symbol, CancellationToken ct);

    Task UpsertRuleAsync(AlertRule rule, CancellationToken ct);

    Task DeleteRuleAsync(string ruleId, CancellationToken ct);

    Task InsertEventAsync(AlertEvent evt, CancellationToken ct);

    Task<IReadOnlyList<AlertEvent>> GetEventsAsync(string? symbol, int limit, CancellationToken ct);
}

