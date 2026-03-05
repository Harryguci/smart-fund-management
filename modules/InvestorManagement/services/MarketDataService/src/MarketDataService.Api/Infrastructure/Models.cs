namespace MarketDataService.Api.Infrastructure;

internal sealed record SymbolConfig(
    string Symbol,
    bool IsActive,
    string PollingTier,
    DateTimeOffset CreatedAt
);

internal sealed record NormalizedQuote(
    string Symbol,
    string Currency,
    decimal LastPrice,
    decimal? Bid,
    decimal? Ask,
    long? Volume,
    DateTimeOffset TsUtc,
    DateTimeOffset? ProviderTsUtc,
    string Provider,
    long? Sequence
);

