namespace MarketDataService.Api.Infrastructure;

internal sealed class MarketDataOptions
{
    public ProviderOptions Provider { get; init; } = new();

    public string[] Symbols { get; init; } = Array.Empty<string>();

    public int PollingIntervalSeconds { get; init; } = 5;

    public int MaxQuoteAgeSeconds { get; init; } = 10;

    public int MaxHistoryRows { get; init; } = 5000;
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
}

