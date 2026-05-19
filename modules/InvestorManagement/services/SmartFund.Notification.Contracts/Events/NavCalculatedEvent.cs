namespace SmartFund.Notification.Contracts.Events;

public sealed record NavCalculatedEvent
{
    public string EventType { get; init; } = "fund.nav.calculated";
    public string FundId { get; init; } = default!;
    public string Currency { get; init; } = "VND";
    public decimal NavValue { get; init; }
    public DateTime CalculationDate { get; init; }
    public string Status { get; init; } = "Completed";
    public DateTimeOffset AsOf { get; init; }
    public bool UsedStaleQuotes { get; init; }
}
