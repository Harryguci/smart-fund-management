using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record SymbolConfigDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; init; } = true;

    [JsonPropertyName("pollingTier")]
    public string PollingTier { get; init; } = "default";

    [JsonPropertyName("providerName")]
    public string ProviderName { get; init; } = "";

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed record UpsertSymbolRequest
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; init; } = true;

    [JsonPropertyName("pollingTier")]
    public string PollingTier { get; init; } = "default";

    [JsonPropertyName("providerName")]
    public string? ProviderName { get; init; }
}

