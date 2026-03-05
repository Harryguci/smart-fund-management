namespace FundBalanceService.Api.Infrastructure;

internal sealed record NavCalculatedEvent
{
    public string EventType { get; init; } = "fund.nav.calculated";
    public string FundId { get; init; } = default!;
    public string Currency { get; init; } = "USD";
    public decimal NavValue { get; init; }
    public DateTimeOffset AsOf { get; init; }
    public bool UsedStaleQuotes { get; init; }
}

