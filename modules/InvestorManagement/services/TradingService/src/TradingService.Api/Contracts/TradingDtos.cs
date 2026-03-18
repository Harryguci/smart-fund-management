using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderSide
{
    Buy,
    Sell
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderType
{
    Market,
    Limit
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected,
    PartiallyExecuted,
    Completed,
    Cancelled
}

public sealed record CreatePortfolioRequest(
    [property: JsonPropertyName("fundId")] string FundId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("baseCurrency")] string? BaseCurrency);

public sealed record PortfolioDto(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("fundId")] string FundId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("baseCurrency")] string BaseCurrency,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt);

public sealed record CreateOrderRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("side")] OrderSide Side,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("orderType")] OrderType OrderType,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("limitPrice")] decimal? LimitPrice,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CancelOrderRequest(
    [property: JsonPropertyName("reason")] string? Reason);

public sealed record RejectOrderRequest(
    [property: JsonPropertyName("reason")] string? Reason);

public sealed class OrderDto
{
    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    // Keep these as strings to match DB column types for Dapper.
    [JsonPropertyName("side")]
    public string Side { get; set; } = string.Empty;

    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = string.Empty;

    [JsonPropertyName("orderType")]
    public string OrderType { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("limitPrice")]
    public decimal? LimitPrice { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("executedQuantity")]
    public decimal ExecutedQuantity { get; set; }

    [JsonPropertyName("executedNotional")]
    public decimal ExecutedNotional { get; set; }

    [JsonPropertyName("createdBy")]
    public string CreatedBy { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("submittedBy")]
    public string? SubmittedBy { get; set; }

    [JsonPropertyName("submittedAt")]
    public DateTime? SubmittedAt { get; set; }

    [JsonPropertyName("approvedBy")]
    public string? ApprovedBy { get; set; }

    [JsonPropertyName("approvedAt")]
    public DateTime? ApprovedAt { get; set; }

    [JsonPropertyName("cancelledBy")]
    public string? CancelledBy { get; set; }

    [JsonPropertyName("cancelledAt")]
    public DateTime? CancelledAt { get; set; }

    [JsonPropertyName("cancelReason")]
    public string? CancelReason { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public sealed record OrderQuery(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("status")] OrderStatus? Status,
    [property: JsonPropertyName("symbol")] string? Symbol,
    [property: JsonPropertyName("from")] DateTimeOffset? From,
    [property: JsonPropertyName("to")] DateTimeOffset? To,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record RecordExecutionRequest(
    [property: JsonPropertyName("executedQty")] decimal ExecutedQty,
    [property: JsonPropertyName("executedPrice")] decimal ExecutedPrice,
    [property: JsonPropertyName("executedAt")] DateTimeOffset ExecutedAt,
    [property: JsonPropertyName("venue")] string? Venue);

public sealed class ExecutionDto
{
    [JsonPropertyName("executionId")]
    public Guid ExecutionId { get; set; }

    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("executedQty")]
    public decimal ExecutedQty { get; set; }

    [JsonPropertyName("executedPrice")]
    public decimal ExecutedPrice { get; set; }

    [JsonPropertyName("executedAt")]
    public DateTime ExecutedAt { get; set; }

    [JsonPropertyName("venue")]
    public string? Venue { get; set; }

    [JsonPropertyName("recordedBy")]
    public string RecordedBy { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }
}

public sealed class PositionDto
{
    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("avgCost")]
    public decimal AvgCost { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public sealed class OrderStatusHistoryDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    // Keep these as strings for Dapper materialization.
    [JsonPropertyName("fromStatus")]
    public string? FromStatus { get; set; }

    [JsonPropertyName("toStatus")]
    public string ToStatus { get; set; } = string.Empty;

    [JsonPropertyName("changedBy")]
    public string ChangedBy { get; set; } = string.Empty;

    [JsonPropertyName("changedAt")]
    public DateTime ChangedAt { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}

