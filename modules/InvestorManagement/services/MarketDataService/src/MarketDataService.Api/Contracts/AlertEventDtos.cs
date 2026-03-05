using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record AlertEventDto
{
    [JsonPropertyName("id")]
    public long Id { get; init; }

    [JsonPropertyName("ruleId")]
    public string RuleId { get; init; } = default!;

    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("condition")]
    public string Condition { get; init; } = default!;

    [JsonPropertyName("threshold")]
    public decimal Threshold { get; init; }

    [JsonPropertyName("triggerPrice")]
    public decimal TriggerPrice { get; init; }

    [JsonPropertyName("severity")]
    public string Severity { get; init; } = "medium";

    [JsonPropertyName("triggeredAt")]
    public DateTimeOffset TriggeredAt { get; init; }
}

