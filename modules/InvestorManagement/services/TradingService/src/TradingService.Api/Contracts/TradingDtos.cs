using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AssetClass
{
    Cash,
    Stock,
    Bond,
    ETF,
    RealEstate,
    Other
}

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

// Phase 4: Time-in-Force
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TimeInForce
{
    Day,
    GTC,
    IOC,
    FOK
}

// Phase 4: Amendment Type
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AmendmentType
{
    Quantity,
    LimitPrice,
    StopPrice,
    TIF,
    TrailingStop
}

// Phase 4: Commission Type
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CommissionType
{
    Broker,
    Exchange,
    Tax,
    Fee
}

// Phase 4: Settlement Batch Type
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SettlementBatchType
{
    DailyNetting,
    TradeForTrade
}

// Phase 4: Settlement Batch Status
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SettlementBatchStatus
{
    Pending,
    Settled,
    Failed,
    PartiallySettled
}

// Phase 4: Settlement Item Direction
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SettlementDirection
{
    Receive,
    Pay
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PortfolioMoneyFlowType
{
    CapitalContribution,
    CapitalWithdrawal,
    TradeBuy,
    TradeSell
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
    [property: JsonPropertyName("createdAt")] DateTime CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTime UpdatedAt);

public sealed record CreateOrderRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("side")] OrderSide Side,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("assetClass")] AssetClass AssetClass,
    [property: JsonPropertyName("orderType")] OrderType OrderType,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("limitPrice")] decimal? LimitPrice,
    [property: JsonPropertyName("notes")] string? Notes,
    // Phase 4: Enhanced Order Types
    [property: JsonPropertyName("timeInForce")] TimeInForce? TimeInForce = null,
    [property: JsonPropertyName("stopPrice")] decimal? StopPrice = null,
    [property: JsonPropertyName("trailingStopPercent")] decimal? TrailingStopPercent = null,
    [property: JsonPropertyName("settlementDate")] DateOnly? SettlementDate = null);

public sealed record CancelOrderRequest(
    [property: JsonPropertyName("reason")] string? Reason);

public sealed record RejectOrderRequest(
    [property: JsonPropertyName("reason")] string? Reason);

// Phase 4: Order Amendment Request
public sealed record AmendOrderRequest(
    [property: JsonPropertyName("newQuantity")] decimal? NewQuantity,
    [property: JsonPropertyName("newLimitPrice")] decimal? NewLimitPrice,
    [property: JsonPropertyName("newStopPrice")] decimal? NewStopPrice,
    [property: JsonPropertyName("newTimeInForce")] TimeInForce? NewTimeInForce,
    [property: JsonPropertyName("newTrailingStopPercent")] decimal? NewTrailingStopPercent,
    [property: JsonPropertyName("reason")] string? Reason);

// Phase 4: Commission Tracking DTOs
public sealed record AddCommissionRequest(
    [property: JsonPropertyName("commissionType")] CommissionType CommissionType,
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("executionId")] Guid? ExecutionId,
    [property: JsonPropertyName("description")] string? Description);

public sealed class OrderCommissionDto
{
    [JsonPropertyName("commissionId")]
    public Guid CommissionId { get; set; }

    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("executionId")]
    public Guid? ExecutionId { get; set; }

    [JsonPropertyName("commissionType")]
    public string CommissionType { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }
}

// Phase 4: Settlement Batch DTOs
public sealed record CreateSettlementBatchRequest(
    [property: JsonPropertyName("batchType")] SettlementBatchType BatchType,
    [property: JsonPropertyName("settlementDate")] DateOnly SettlementDate,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record AddSettlementItemRequest(
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("settlementAmount")] decimal SettlementAmount,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("direction")] SettlementDirection Direction);

public sealed record UpdateSettlementItemStatusRequest(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("failureReason")] string? FailureReason);

public sealed record UpdateSettlementBatchStatusRequest(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed class SettlementBatchDto
{
    [JsonPropertyName("batchId")]
    public Guid BatchId { get; set; }

    [JsonPropertyName("batchType")]
    public string BatchType { get; set; } = string.Empty;

    [JsonPropertyName("settlementDate")]
    public DateOnly SettlementDate { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("totalSettlementAmount")]
    public decimal TotalSettlementAmount { get; set; }

    [JsonPropertyName("totalItems")]
    public int TotalItems { get; set; }

    [JsonPropertyName("settledItems")]
    public int SettledItems { get; set; }

    [JsonPropertyName("failedItems")]
    public int FailedItems { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("settledAt")]
    public DateTime? SettledAt { get; set; }

    [JsonPropertyName("processedBy")]
    public string? ProcessedBy { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public sealed class SettlementBatchItemDto
{
    [JsonPropertyName("itemId")]
    public Guid ItemId { get; set; }

    [JsonPropertyName("batchId")]
    public Guid BatchId { get; set; }

    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("settlementAmount")]
    public decimal SettlementAmount { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("direction")]
    public string Direction { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("failureReason")]
    public string? FailureReason { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("settledAt")]
    public DateTime? SettledAt { get; set; }
}

// Phase 4: Amendment DTO
public sealed class AmendmentDto
{
    [JsonPropertyName("amendmentId")]
    public Guid AmendmentId { get; set; }

    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("amendmentType")]
    public string AmendmentType { get; set; } = string.Empty;

    [JsonPropertyName("oldQuantity")]
    public decimal? OldQuantity { get; set; }

    [JsonPropertyName("newQuantity")]
    public decimal? NewQuantity { get; set; }

    [JsonPropertyName("oldLimitPrice")]
    public decimal? OldLimitPrice { get; set; }

    [JsonPropertyName("newLimitPrice")]
    public decimal? NewLimitPrice { get; set; }

    [JsonPropertyName("oldStopPrice")]
    public decimal? OldStopPrice { get; set; }

    [JsonPropertyName("newStopPrice")]
    public decimal? NewStopPrice { get; set; }

    [JsonPropertyName("oldTimeInForce")]
    public string? OldTimeInForce { get; set; }

    [JsonPropertyName("newTimeInForce")]
    public string? NewTimeInForce { get; set; }

    [JsonPropertyName("oldTrailingStopPercent")]
    public decimal? OldTrailingStopPercent { get; set; }

    [JsonPropertyName("newTrailingStopPercent")]
    public decimal? NewTrailingStopPercent { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("changedBy")]
    public string ChangedBy { get; set; } = string.Empty;

    [JsonPropertyName("changedAt")]
    public DateTime ChangedAt { get; set; }
}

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

    [JsonPropertyName("assetClass")]
    public string AssetClass { get; set; } = "Stock";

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

    // Phase 4: Enhanced Order Types
    [JsonPropertyName("timeInForce")]
    public string? TimeInForce { get; set; }

    [JsonPropertyName("stopPrice")]
    public decimal? StopPrice { get; set; }

    [JsonPropertyName("trailingStopPercent")]
    public decimal? TrailingStopPercent { get; set; }

    [JsonPropertyName("stopTriggered")]
    public bool StopTriggered { get; set; }

    [JsonPropertyName("stopTriggeredAt")]
    public DateTime? StopTriggeredAt { get; set; }

    [JsonPropertyName("originalOrderType")]
    public string? OriginalOrderType { get; set; }

    [JsonPropertyName("settlementDate")]
    public DateOnly? SettlementDate { get; set; }

    [JsonPropertyName("commissionAmount")]
    public decimal? CommissionAmount { get; set; }

    [JsonPropertyName("commissionCurrency")]
    public string? CommissionCurrency { get; set; }

    [JsonPropertyName("parentOrderId")]
    public Guid? ParentOrderId { get; set; }

    [JsonPropertyName("triggeredByStopOrderId")]
    public Guid? TriggeredByStopOrderId { get; set; }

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

    [JsonPropertyName("assetClass")]
    public string AssetClass { get; set; } = "Stock";

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("avgCost")]
    public decimal AvgCost { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public sealed class CashBalanceDto
{
    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("balance")]
    public decimal Balance { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public sealed record CreatePortfolioMoneyFlowRequest(
    [property: JsonPropertyName("entryType")] PortfolioMoneyFlowType EntryType,
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("occurredAt")] DateTimeOffset OccurredAt,
    [property: JsonPropertyName("source")] string? Source,
    [property: JsonPropertyName("reason")] string? Reason,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CreateCertificateSettlementMoneyFlowRequest(
    [property: JsonPropertyName("fundId")] string FundId,
    [property: JsonPropertyName("settlementKey")] string SettlementKey,
    [property: JsonPropertyName("movementType")] string MovementType,
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("investorId")] Guid InvestorId,
    [property: JsonPropertyName("referenceId")] string? ReferenceId = null);

public sealed record PortfolioMoneyFlowQuery(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("from")] DateTimeOffset? From,
    [property: JsonPropertyName("to")] DateTimeOffset? To,
    [property: JsonPropertyName("entryType")] PortfolioMoneyFlowType? EntryType,
    [property: JsonPropertyName("limit")] int? Limit = null);

public sealed class PortfolioMoneyFlowDto
{
    [JsonPropertyName("entryId")]
    public Guid EntryId { get; set; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("fundId")]
    public string FundId { get; set; } = string.Empty;

    [JsonPropertyName("entryType")]
    public string EntryType { get; set; } = string.Empty;

    [JsonPropertyName("direction")]
    public string Direction { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; set; }

    [JsonPropertyName("source")]
    public string? Source { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("sourceOrderId")]
    public Guid? SourceOrderId { get; set; }

    [JsonPropertyName("sourceExecutionId")]
    public Guid? SourceExecutionId { get; set; }

    [JsonPropertyName("isSystemGenerated")]
    public bool IsSystemGenerated { get; set; }

    [JsonPropertyName("createdBy")]
    public string CreatedBy { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }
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

