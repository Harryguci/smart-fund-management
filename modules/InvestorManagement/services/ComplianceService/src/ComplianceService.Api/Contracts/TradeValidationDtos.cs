using System.Text.Json.Serialization;

namespace ComplianceService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TradeValidationStatus
{
    Pass,
    Fail,
    Warning
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TradeOrderSide
{
    Buy,
    Sell
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TradeOrderType
{
    Market,
    Limit,
    Stop,
    StopLimit
}

public sealed record ComplianceValidationRequestDto(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("fundId")] string FundId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("side")] TradeOrderSide Side,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("orderType")] TradeOrderType OrderType,
    [property: JsonPropertyName("limitPrice")] decimal? LimitPrice,
    [property: JsonPropertyName("currentPositionQuantity")] decimal? CurrentPositionQuantity,
    [property: JsonPropertyName("currentPositionAvgCost")] decimal? CurrentPositionAvgCost,
    [property: JsonPropertyName("actor")] string Actor);

public sealed record ComplianceValidationResponseDto(
    [property: JsonPropertyName("validationStatus")] TradeValidationStatus ValidationStatus,
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("breachCode")] string? BreachCode,
    [property: JsonPropertyName("breachDescription")] string? BreachDescription,
    [property: JsonPropertyName("severity")] string? Severity,
    [property: JsonPropertyName("suggestedAction")] string? SuggestedAction);

public sealed record CreateComplianceBreachDto
{
    public required string FundId { get; init; }
    public required string FundName { get; init; }
    public required string RuleCode { get; init; }
    public required string RuleDescription { get; init; }
    public ComplianceSeverityDto Severity { get; init; }
    public required string MetricName { get; init; }
    public decimal MetricValue { get; init; }
    public decimal LimitValue { get; init; }
    public string? Currency { get; init; }
}
