using System.Text.Json.Serialization;

namespace MarketDataService.Api.Contracts;

public sealed record AlertRuleDto
{
    [JsonPropertyName("ruleId")]
    public string RuleId { get; init; } = default!;

    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("condition")]
    public string Condition { get; init; } = "price_gt";

    [JsonPropertyName("threshold")]
    public decimal Threshold { get; init; }

    [JsonPropertyName("cooldownSeconds")]
    public int CooldownSeconds { get; init; } = 300;

    [JsonPropertyName("severity")]
    public string Severity { get; init; } = "medium";

    [JsonPropertyName("isActive")]
    public bool IsActive { get; init; } = true;

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed record UpsertAlertRuleRequest
{
    [JsonPropertyName("ruleId")]
    public string? RuleId { get; init; }

    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("condition")]
    public string Condition { get; init; } = "price_gt";

    [JsonPropertyName("threshold")]
    public decimal Threshold { get; init; }

    [JsonPropertyName("cooldownSeconds")]
    public int CooldownSeconds { get; init; } = 300;

    [JsonPropertyName("severity")]
    public string Severity { get; init; } = "medium";

    [JsonPropertyName("isActive")]
    public bool IsActive { get; init; } = true;
}

