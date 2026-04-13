using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record UpsertPriceOverrideRequest
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = "";

    [JsonPropertyName("overridePrice")]
    public decimal OverridePrice { get; init; }

    [JsonPropertyName("reason")]
    public string? Reason { get; init; }
}

public sealed record PriceOverrideDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = "";

    [JsonPropertyName("overridePrice")]
    public decimal OverridePrice { get; init; }

    [JsonPropertyName("reason")]
    public string? Reason { get; init; }

    [JsonPropertyName("updatedAtUtc")]
    public DateTimeOffset UpdatedAtUtc { get; init; }
}
