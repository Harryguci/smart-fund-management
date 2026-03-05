using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record TestAlertRequest
{
    [JsonPropertyName("ruleId")]
    public string RuleId { get; init; } = default!;

    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("condition")]
    public string Condition { get; init; } = "price_gt";

    [JsonPropertyName("triggerPrice")]
    public decimal TriggerPrice { get; init; }

    [JsonPropertyName("severity")]
    public string Severity { get; init; } = "medium";
}

