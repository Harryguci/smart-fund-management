using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ComplianceValidationStatus
{
    Pass,
    Fail,
    Warning
}

public sealed record ComplianceValidationRequestDto(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("fundId")] string FundId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("side")] OrderSide Side,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("orderType")] OrderType OrderType,
    [property: JsonPropertyName("limitPrice")] decimal? LimitPrice,
    [property: JsonPropertyName("currentPositionQuantity")] decimal? CurrentPositionQuantity,
    [property: JsonPropertyName("currentPositionAvgCost")] decimal? CurrentPositionAvgCost,
    [property: JsonPropertyName("actor")] string Actor);

public sealed record ComplianceValidationResponseDto(
    [property: JsonPropertyName("validationStatus")] ComplianceValidationStatus ValidationStatus,
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("breachCode")] string? BreachCode,
    [property: JsonPropertyName("breachDescription")] string? BreachDescription,
    [property: JsonPropertyName("severity")] string? Severity,
    [property: JsonPropertyName("suggestedAction")] string? SuggestedAction);