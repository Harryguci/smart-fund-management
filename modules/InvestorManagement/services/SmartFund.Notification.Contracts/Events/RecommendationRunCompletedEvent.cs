namespace SmartFund.Notification.Contracts.Events;

public sealed class RecommendationRunCompletedEvent
{
    public string EventType { get; init; } = "ai.recommendations.run.completed";
    public string RunId { get; init; } = default!;
    public string? TenantId { get; init; }
    public int SymbolCount { get; init; }
    public string TriggerType { get; init; } = "manual";
    public DateTimeOffset CompletedAt { get; init; }
}
