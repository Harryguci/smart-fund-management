using System.Text.Json.Serialization;

namespace ComplianceService.Api.Contracts;

public enum ComplianceBreachStatusDto
{
    Open,
    Investigating,
    Approved,
    Rejected,
    Closed
}

public enum ComplianceSeverityDto
{
    Low,
    Medium,
    High,
    Critical
}

public sealed record ComplianceBreachDto
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = default!;

    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("fundName")]
    public string FundName { get; init; } = default!;

    [JsonPropertyName("ruleCode")]
    public string RuleCode { get; init; } = default!;

    [JsonPropertyName("ruleDescription")]
    public string RuleDescription { get; init; } = default!;

    [JsonPropertyName("severity")]
    public ComplianceSeverityDto Severity { get; init; }

    [JsonPropertyName("status")]
    public ComplianceBreachStatusDto Status { get; init; }

    [JsonPropertyName("openedAt")]
    public DateTimeOffset OpenedAt { get; init; }

    [JsonPropertyName("lastUpdatedAt")]
    public DateTimeOffset LastUpdatedAt { get; init; }

    [JsonPropertyName("metricName")]
    public string MetricName { get; init; } = default!;

    [JsonPropertyName("metricValue")]
    public decimal MetricValue { get; init; }

    [JsonPropertyName("limitValue")]
    public decimal LimitValue { get; init; }

    [JsonPropertyName("currency")]
    public string? Currency { get; init; }
}

public sealed record ComplianceBreachFiltersDto
{
    public ComplianceBreachStatusDto? Status { get; init; }
    public ComplianceSeverityDto? Severity { get; init; }
    public string? FundId { get; init; }
    public string? RuleCode { get; init; }
}

public enum ComplianceActionTypeDto
{
    Approve,
    Reject,
    Investigating
}

public sealed record ComplianceActionRequestDto
{
    [JsonPropertyName("action")]
    public ComplianceActionTypeDto Action { get; init; }

    [JsonPropertyName("comment")]
    public string Comment { get; init; } = default!;
}

