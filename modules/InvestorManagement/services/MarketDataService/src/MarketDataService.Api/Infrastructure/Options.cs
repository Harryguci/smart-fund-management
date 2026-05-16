namespace MarketDataService.Api.Infrastructure;

internal sealed class MarketDataOptions
{
    public ProviderOptions Provider { get; init; } = new();

    public string[] Symbols { get; init; } = Array.Empty<string>();

    public BenchmarkEntry[] Benchmarks { get; init; } = Array.Empty<BenchmarkEntry>();

    public PriceOverrideOptions PriceOverride { get; init; } = new();

    public int PollingIntervalSeconds { get; init; } = 5;

    public int MaxQuoteAgeSeconds { get; init; } = 10;

    /// <summary>
    /// When false, GET /quotes serves Redis/DB only and never calls external providers on read.
    /// </summary>
    public bool AllowProviderFallbackOnRead { get; init; }

    public int MaxHistoryRows { get; init; } = 5000;
}

internal sealed class BenchmarkEntry
{
    public string Key { get; init; } = "";

    public string Symbol { get; init; } = "";

    public string DisplayName { get; init; } = "";
}

internal sealed class PriceOverrideOptions
{
    /// <summary>Maximum absolute percent deviation from the latest stored quote (e.g. 0.02 = 2%).</summary>
    public decimal MaxDeviationPercent { get; init; } = 0.02m;
}

internal sealed class ProviderOptions
{
    public string Mode { get; init; } = "Mock";

    public string BaseUrl { get; init; } = string.Empty;

    public string ApiKey { get; init; } = string.Empty;

    public string QuotesPath { get; init; } = "/quotes";

    public string ApiKeyHeaderName { get; init; } = "X-API-Key";

    public string SymbolField { get; init; } = "symbol";

    public string PriceField { get; init; } = "price";

    public string TimestampField { get; init; } = "timestamp";

    public AlphaVantageProviderOptions AlphaVantage { get; init; } = new();

    public MassiveProviderOptions Massive { get; init; } = new();
}

internal sealed class AlphaVantageProviderOptions
{
    public string BaseUrl { get; init; } = "https://www.alphavantage.co";

    public string QueryPath { get; init; } = "/query";

    public string ApiKey { get; init; } = string.Empty;

    public string QuoteFunction { get; init; } = "GLOBAL_QUOTE";

    public int BulkMaxSymbolsPerRequest { get; init; } = 100;

    public int RequestTimeoutSeconds { get; init; } = 10;

    public int MinDelayBetweenRequestsMs { get; init; } = 15000;

    public string Entitlement { get; init; } = string.Empty;
}

internal sealed class MassiveProviderOptions
{
    public string BaseUrl { get; init; } = "https://api.massive.com";

    public string ApiKey { get; init; } = string.Empty;

    /// <summary>
    /// Where to send the API key. Massive's generated JS client uses query string <c>apiKey</c> by default.
    /// Use <c>Authorization</c> for <c>Authorization: {AuthScheme} {ApiKey}</c>, or <c>Header</c> for a custom header.
    /// </summary>
    public string ApiKeyLocation { get; init; } = "Query";

    public string ApiKeyQueryParam { get; init; } = "apiKey";

    public string ApiKeyHeaderName { get; init; } = "X-API-Key";

    public string AuthScheme { get; init; } = "Bearer";

    public string SnapshotPath { get; init; } = "/v3/snapshot";

    public string LastTradePathTemplate { get; init; } = "/v2/last/trade/{ticker}";

    public string LastQuotePathTemplate { get; init; } = "/v2/last/nbbo/{ticker}";

    public int SnapshotBatchSize { get; init; } = 200;

    public bool EnablePerSymbolFallback { get; init; } = true;

    public int RequestTimeoutSeconds { get; init; } = 10;
}

