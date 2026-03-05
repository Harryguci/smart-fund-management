using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record QuoteDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "USD";

    [JsonPropertyName("lastPrice")]
    public decimal LastPrice { get; init; }

    [JsonPropertyName("bid")]
    public decimal? Bid { get; init; }

    [JsonPropertyName("ask")]
    public decimal? Ask { get; init; }

    [JsonPropertyName("volume")]
    public long? Volume { get; init; }

    [JsonPropertyName("tsUtc")]
    public DateTimeOffset TsUtc { get; init; }

    [JsonPropertyName("providerTsUtc")]
    public DateTimeOffset? ProviderTsUtc { get; init; }

    [JsonPropertyName("provider")]
    public string Provider { get; init; } = "unknown";

    [JsonPropertyName("sequence")]
    public long? Sequence { get; init; }
}

public sealed record QuoteHistoryPointDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("tsUtc")]
    public DateTimeOffset TsUtc { get; init; }

    [JsonPropertyName("lastPrice")]
    public decimal LastPrice { get; init; }

    [JsonPropertyName("bid")]
    public decimal? Bid { get; init; }

    [JsonPropertyName("ask")]
    public decimal? Ask { get; init; }

    [JsonPropertyName("volume")]
    public long? Volume { get; init; }

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "USD";

    [JsonPropertyName("provider")]
    public string Provider { get; init; } = "unknown";
}

