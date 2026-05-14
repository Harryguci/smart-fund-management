using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record EodBarPointDto
{
    [JsonPropertyName("barDate")]
    public string BarDate { get; init; } = "";

    [JsonPropertyName("open")]
    public decimal Open { get; init; }

    [JsonPropertyName("high")]
    public decimal High { get; init; }

    [JsonPropertyName("low")]
    public decimal Low { get; init; }

    [JsonPropertyName("close")]
    public decimal Close { get; init; }

    [JsonPropertyName("volume")]
    public long? Volume { get; init; }

    [JsonPropertyName("currency")]
    public string? Currency { get; init; }

    [JsonPropertyName("provider")]
    public string Provider { get; init; } = "eoddata";

    [JsonPropertyName("sourceTsUtc")]
    public DateTimeOffset? SourceTsUtc { get; init; }
}

public sealed record EodBarsResponseDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = "";

    [JsonPropertyName("exchange")]
    public string? Exchange { get; init; }

    [JsonPropertyName("bars")]
    public IReadOnlyList<EodBarPointDto> Bars { get; init; } = Array.Empty<EodBarPointDto>();
}

public sealed record EodSyncResponseDto
{
    [JsonPropertyName("symbolCount")]
    public int SymbolCount { get; init; }

    [JsonPropertyName("barsUpserted")]
    public long BarsUpserted { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
