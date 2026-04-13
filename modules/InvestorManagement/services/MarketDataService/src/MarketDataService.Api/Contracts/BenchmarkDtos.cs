using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record BenchmarkConfigDto
{
    [JsonPropertyName("key")]
    public string Key { get; init; } = "";

    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = "";

    [JsonPropertyName("displayName")]
    public string DisplayName { get; init; } = "";
}
