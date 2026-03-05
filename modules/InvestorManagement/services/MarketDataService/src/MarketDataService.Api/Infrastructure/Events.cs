namespace MarketDataService.Api.Infrastructure;

internal sealed record MarketQuoteUpdatedEvent
{
    public string EventType { get; init; } = "market.quote.updated";
    public string Symbol { get; init; } = default!;
    public string Currency { get; init; } = "USD";
    public decimal LastPrice { get; init; }
    public decimal? Bid { get; init; }
    public decimal? Ask { get; init; }
    public long? Volume { get; init; }
    public DateTimeOffset TsUtc { get; init; }
    public DateTimeOffset? ProviderTsUtc { get; init; }
    public string Provider { get; init; } = "unknown";
    public long? Sequence { get; init; }
    public DateTimeOffset IngestedAt { get; init; }
    public Guid IngestId { get; init; }
}

