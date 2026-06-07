using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record QuoteDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "VND";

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

    /// <summary>Prior stored quote price used for change (strictly before latest timestamp).</summary>
    [JsonPropertyName("previousLastPrice")]
    public decimal? PreviousLastPrice { get; init; }

    [JsonPropertyName("change")]
    public decimal? Change { get; init; }

    [JsonPropertyName("changePercent")]
    public decimal? ChangePercent { get; init; }

    [JsonPropertyName("isPriceOverridden")]
    public bool IsPriceOverridden { get; init; }
}

public sealed record QuoteHistoryPointDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("tsUtc")]
    public DateTimeOffset TsUtc { get; init; }

    [JsonPropertyName("providerTsUtc")]
    public DateTimeOffset? ProviderTsUtc { get; init; }

    [JsonPropertyName("sequence")]
    public long? Sequence { get; init; }

    [JsonPropertyName("lastPrice")]
    public decimal LastPrice { get; init; }

    [JsonPropertyName("bid")]
    public decimal? Bid { get; init; }

    [JsonPropertyName("ask")]
    public decimal? Ask { get; init; }

    [JsonPropertyName("volume")]
    public long? Volume { get; init; }

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "VND";

    [JsonPropertyName("provider")]
    public string Provider { get; init; } = "unknown";
}

