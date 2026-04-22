using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LiquidationPlanStatus
{
    Draft,
    Submitted,
    Approved,
    Executing,
    Completed,
    Cancelled,
    Failed,
    Rejected
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LiquidationTaskStatus
{
    Pending,
    GeneratingOrders,
    OrdersCreated,
    Executing,
    Completed,
    Failed,
    Cancelled
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TaxLotSelectionStrategy
{
    FIFO,           // First-In, First-Out
    LIFO,           // Last-In, First-Out
    HighestCost,    // Sell highest cost lots first
    SpecificIdentification, // Manual selection
    WeightedAverage // Pro-rata from all lots
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LiquidationType
{
    FullDivestment,     // Liquidate entire portfolio
    PartialDivestment,  // Liquidate specific percentage/amount
    Rebalancing,        // Rebalance to target allocation
    ForcedLiquidation   // Regulatory or margin call
}

public sealed record CreateLiquidationPlanRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("liquidationType")] LiquidationType LiquidationType,
    [property: JsonPropertyName("targetPercentage")] decimal? TargetPercentage,
    [property: JsonPropertyName("targetAmount")] decimal? TargetAmount,
    [property: JsonPropertyName("targetCompletionDate")] DateTimeOffset? TargetCompletionDate,
    [property: JsonPropertyName("currency")] string Currency = "USD",
    [property: JsonPropertyName("taxLotStrategy")] TaxLotSelectionStrategy TaxLotStrategy = TaxLotSelectionStrategy.FIFO,
    [property: JsonPropertyName("allowPartialExecution")] bool AllowPartialExecution = true,
    [property: JsonPropertyName("notes")] string? Notes = null);

public sealed class LiquidationPlanDto
{
    [JsonPropertyName("planId")] public Guid PlanId { get; set; }
    [JsonPropertyName("portfolioId")] public Guid PortfolioId { get; set; }
    [JsonPropertyName("portfolioName")] public string PortfolioName { get; set; } = string.Empty;
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("liquidationType")] public LiquidationType LiquidationType { get; set; }
    [JsonPropertyName("status")] public LiquidationPlanStatus Status { get; set; }
    [JsonPropertyName("targetPercentage")] public decimal? TargetPercentage { get; set; }
    [JsonPropertyName("targetAmount")] public decimal? TargetAmount { get; set; }
    [JsonPropertyName("currency")] public string Currency { get; set; } = string.Empty;
    [JsonPropertyName("targetCompletionDate")] public DateTimeOffset? TargetCompletionDate { get; set; }
    [JsonPropertyName("taxLotStrategy")] public TaxLotSelectionStrategy TaxLotStrategy { get; set; }
    [JsonPropertyName("allowPartialExecution")] public bool AllowPartialExecution { get; set; }
    [JsonPropertyName("complianceStatus")] public string? ComplianceStatus { get; set; }
    [JsonPropertyName("complianceNotes")] public string? ComplianceNotes { get; set; }
    [JsonPropertyName("totalTasks")] public int TotalTasks { get; set; }
    [JsonPropertyName("completedTasks")] public int CompletedTasks { get; set; }
    [JsonPropertyName("totalTargetValue")] public decimal? TotalTargetValue { get; set; }
    [JsonPropertyName("executedValue")] public decimal ExecutedValue { get; set; }
    [JsonPropertyName("progressPercentage")] public decimal ProgressPercentage { get; set; }
    [JsonPropertyName("createdBy")] public string CreatedBy { get; set; } = string.Empty;
    [JsonPropertyName("createdAt")] public DateTimeOffset CreatedAt { get; set; }
    [JsonPropertyName("submittedBy")] public string? SubmittedBy { get; set; }
    [JsonPropertyName("submittedAt")] public DateTimeOffset? SubmittedAt { get; set; }
    [JsonPropertyName("approvedBy")] public string? ApprovedBy { get; set; }
    [JsonPropertyName("approvedAt")] public DateTimeOffset? ApprovedAt { get; set; }
    [JsonPropertyName("executedBy")] public string? ExecutedBy { get; set; }
    [JsonPropertyName("executedAt")] public DateTimeOffset? ExecutedAt { get; set; }
    [JsonPropertyName("cancelledBy")] public string? CancelledBy { get; set; }
    [JsonPropertyName("cancelledAt")] public DateTimeOffset? CancelledAt { get; set; }
    [JsonPropertyName("cancelReason")] public string? CancelReason { get; set; }
    [JsonPropertyName("updatedAt")] public DateTimeOffset UpdatedAt { get; set; }
    [JsonPropertyName("notes")] public string? Notes { get; set; }
}

public sealed record LiquidationTaskDto(
    [property: JsonPropertyName("taskId")] Guid TaskId,
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("targetQuantity")] decimal TargetQuantity,
    [property: JsonPropertyName("executedQuantity")] decimal ExecutedQuantity,
    [property: JsonPropertyName("targetPrice")] decimal? TargetPrice,
    [property: JsonPropertyName("status")] LiquidationTaskStatus Status,
    [property: JsonPropertyName("orderBatchId")] string? OrderBatchId,
    [property: JsonPropertyName("generatedOrderCount")] int GeneratedOrderCount,
    [property: JsonPropertyName("completedOrderCount")] int CompletedOrderCount,
    [property: JsonPropertyName("averageExecutionPrice")] decimal? AverageExecutionPrice,
    [property: JsonPropertyName("startedAt")] DateTimeOffset? StartedAt,
    [property: JsonPropertyName("completedAt")] DateTimeOffset? CompletedAt,
    [property: JsonPropertyName("errorMessage")] string? ErrorMessage,
    [property: JsonPropertyName("retryCount")] int RetryCount,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record TaxLotDto(
    [property: JsonPropertyName("lotId")] Guid LotId,
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("availableQuantity")] decimal AvailableQuantity,
    [property: JsonPropertyName("reservedQuantity")] decimal ReservedQuantity,
    [property: JsonPropertyName("costBasis")] decimal CostBasis,
    [property: JsonPropertyName("costPerUnit")] decimal CostPerUnit,
    [property: JsonPropertyName("purchaseDate")] DateTimeOffset PurchaseDate,
    [property: JsonPropertyName("settlementDate")] DateTimeOffset SettlementDate,
    [property: JsonPropertyName("holdingDays")] int HoldingDays,
    [property: JsonPropertyName("sourceExecutionId")] string? SourceExecutionId,
    [property: JsonPropertyName("isActive")] bool IsActive,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record TaxLotAssignmentDto(
    [property: JsonPropertyName("assignmentId")] Guid AssignmentId,
    [property: JsonPropertyName("lotId")] Guid LotId,
    [property: JsonPropertyName("taskId")] Guid? TaskId,
    [property: JsonPropertyName("orderId")] Guid? OrderId,
    [property: JsonPropertyName("assignedQuantity")] decimal AssignedQuantity,
    [property: JsonPropertyName("assignedAt")] DateTimeOffset AssignedAt,
    [property: JsonPropertyName("assignedBy")] string AssignedBy,
    [property: JsonPropertyName("isReleased")] bool IsReleased,
    [property: JsonPropertyName("releasedAt")] DateTimeOffset? ReleasedAt,
    [property: JsonPropertyName("releaseReason")] string? ReleaseReason);

public sealed record CreateBulkOrdersRequest(
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("taskIds")] IReadOnlyList<Guid> TaskIds,
    [property: JsonPropertyName("orderSizeLimit")] decimal? OrderSizeLimit, // Max order size
    [property: JsonPropertyName("venueId")] Guid? VenueId, // Specific venue for execution
    [property: JsonPropertyName("dryRun")] bool DryRun = false); // Preview without creating orders

public sealed record BulkOrderBatchDto(
    [property: JsonPropertyName("batchId")] Guid BatchId,
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("totalOrders")] int TotalOrders,
    [property: JsonPropertyName("createdOrders")] int CreatedOrders,
    [property: JsonPropertyName("failedOrders")] int FailedOrders,
    [property: JsonPropertyName("totalQuantity")] decimal TotalQuantity,
    [property: JsonPropertyName("estimatedProceeds")] decimal? EstimatedProceeds,
    [property: JsonPropertyName("status")] string Status, // "PROCESSING", "COMPLETED", "FAILED"
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("completedAt")] DateTimeOffset? CompletedAt,
    [property: JsonPropertyName("createdBy")] string CreatedBy);

public sealed record LiquidationProgressDto(
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("totalTasks")] int TotalTasks,
    [property: JsonPropertyName("completedTasks")] int CompletedTasks,
    [property: JsonPropertyName("pendingTasks")] int PendingTasks,
    [property: JsonPropertyName("failedTasks")] int FailedTasks,
    [property: JsonPropertyName("totalTargetValue")] decimal? TotalTargetValue,
    [property: JsonPropertyName("executedValue")] decimal ExecutedValue,
    [property: JsonPropertyName("progressPercentage")] decimal ProgressPercentage,
    [property: JsonPropertyName("estimatedCompletionTime")] DateTimeOffset? EstimatedCompletionTime,
    [property: JsonPropertyName("lastUpdated")] DateTimeOffset LastUpdated);

// Query DTOs
public sealed record LiquidationPlanQuery(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("status")] LiquidationPlanStatus? Status,
    [property: JsonPropertyName("liquidationType")] LiquidationType? LiquidationType,
    [property: JsonPropertyName("createdBy")] string? CreatedBy,
    [property: JsonPropertyName("fromDate")] DateTimeOffset? FromDate,
    [property: JsonPropertyName("toDate")] DateTimeOffset? ToDate,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record TaxLotQuery(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("symbol")] string? Symbol,
    [property: JsonPropertyName("isActive")] bool? IsActive,
    [property: JsonPropertyName("hasAvailableQuantity")] bool? HasAvailableQuantity,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 100);

public sealed record CreateTaxLotRequest(
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("costBasis")] decimal CostBasis,
    [property: JsonPropertyName("costPerUnit")] decimal CostPerUnit,
    [property: JsonPropertyName("purchaseDate")] DateTimeOffset PurchaseDate,
    [property: JsonPropertyName("settlementDate")] DateTimeOffset? SettlementDate,
    [property: JsonPropertyName("sourceExecutionId")] string? SourceExecutionId,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record UpdateTaxLotRequest(
    [property: JsonPropertyName("quantity")] decimal? Quantity,
    [property: JsonPropertyName("costBasis")] decimal? CostBasis,
    [property: JsonPropertyName("costPerUnit")] decimal? CostPerUnit,
    [property: JsonPropertyName("purchaseDate")] DateTimeOffset? PurchaseDate,
    [property: JsonPropertyName("settlementDate")] DateTimeOffset? SettlementDate,
    [property: JsonPropertyName("isActive")] bool? IsActive,
    [property: JsonPropertyName("availableQuantity")] decimal? AvailableQuantity,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record RetryLiquidationTaskRequest(
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CancelLiquidationTaskRequest(
    [property: JsonPropertyName("reason")] string Reason);

public sealed record SubmitLiquidationPlanRequest(
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record ApproveLiquidationPlanRequest(
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record RejectLiquidationPlanRequest(
    [property: JsonPropertyName("reason")] string Reason);

public sealed record ExecuteLiquidationPlanRequest(
    [property: JsonPropertyName("executeImmediately")] bool ExecuteImmediately = true,
    [property: JsonPropertyName("notes")] string? Notes = null);

public sealed record CancelLiquidationPlanRequest(
    [property: JsonPropertyName("reason")] string Reason);

public sealed record UpdateLiquidationPlanRequest(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("targetPercentage")] decimal? TargetPercentage,
    [property: JsonPropertyName("targetAmount")] decimal? TargetAmount,
    [property: JsonPropertyName("targetCompletionDate")] DateTimeOffset? TargetCompletionDate,
    [property: JsonPropertyName("taxLotStrategy")] TaxLotSelectionStrategy? TaxLotStrategy,
    [property: JsonPropertyName("allowPartialExecution")] bool? AllowPartialExecution,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record UpdateLiquidationTaskRequest(
    [property: JsonPropertyName("targetQuantity")] decimal? TargetQuantity,
    [property: JsonPropertyName("targetPrice")] decimal? TargetPrice,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record AssignTaxLotsRequest(
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("strategy")] TaxLotSelectionStrategy Strategy = TaxLotSelectionStrategy.FIFO,
    [property: JsonPropertyName("dryRun")] bool DryRun = false);

public sealed record AssignTaxLotsResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("requestedQuantity")] decimal RequestedQuantity,
    [property: JsonPropertyName("assignedQuantity")] decimal AssignedQuantity,
    [property: JsonPropertyName("assignedLotCount")] int AssignedLotCount,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("assignments")] IReadOnlyList<TaxLotAssignmentDto> Assignments,
    [property: JsonPropertyName("assignedAt")] DateTimeOffset AssignedAt);