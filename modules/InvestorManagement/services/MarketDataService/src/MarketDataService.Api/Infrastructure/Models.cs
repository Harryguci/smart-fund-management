namespace MarketDataService.Api.Infrastructure;

internal sealed class SymbolConfig
{
    public string Symbol { get; init; } = "";
    public bool IsActive { get; init; }
    public string PollingTier { get; init; } = "";
    public string ProviderName { get; init; } = "";     // e.g. "vnstock", "alphavantage", "massive"
    public DateTimeOffset CreatedAt { get; init; }
}

internal sealed class PriceOverrideRow
{
    public string Symbol { get; init; } = "";

    public decimal OverridePrice { get; init; }

    public string? Reason { get; init; }

    public string? CreatedBySub { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }
}

internal sealed class NormalizedQuote
{
    public string Symbol { get; init; } = "";
    public string Currency { get; init; } = "";
    public decimal LastPrice { get; init; }
    public decimal? Bid { get; init; }
    public decimal? Ask { get; init; }
    public long? Volume { get; init; }
    public DateTimeOffset TsUtc { get; init; }
    public DateTimeOffset? ProviderTsUtc { get; init; }
    public string Provider { get; init; } = "";
    public long? Sequence { get; init; }
}
