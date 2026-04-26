using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RebalanceRunStatus
{
    Draft,
    Analyzing,
    RecommendationsReady,
    Approved,
    Executing,
    Completed,
    Cancelled,
    Failed
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RebalanceTriggerType
{
    Manual,
    ThresholdDrift,
    Scheduled,
    AllocationPlanActivated
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RebalanceAction
{
    Buy,
    Sell,
    Hold,
    Switch
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RebalancePriority
{
    Critical,
    High,
    Medium,
    Low
}

// ============================================================
// Request DTOs
// ============================================================

public sealed record CreateRebalanceRunRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("allocationPlanId")] Guid AllocationPlanId,
    [property: JsonPropertyName("triggerType")] RebalanceTriggerType TriggerType = RebalanceTriggerType.Manual,
    [property: JsonPropertyName("notes")] string? Notes = null);

public sealed record ApproveRebalanceRunRequest(
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record ExecuteRebalanceRunRequest(
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CancelRebalanceRunRequest(
    [property: JsonPropertyName("reason")] string? Reason);

public sealed record UpdateRebalanceOrderRequest(
    [property: JsonPropertyName("action")] RebalanceAction? Action,
    [property: JsonPropertyName("estimatedQuantity")] decimal? EstimatedQuantity,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CreateRebalanceThresholdRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("allocationTargetId")] Guid? AllocationTargetId,
    [property: JsonPropertyName("driftThreshold")] decimal DriftThreshold,
    [property: JsonPropertyName("minTriggerDays")] int? MinTriggerDays,
    [property: JsonPropertyName("isEnabled")] bool IsEnabled = true,
    [property: JsonPropertyName("notes")] string? Notes = null);

public sealed record UpdateRebalanceThresholdRequest(
    [property: JsonPropertyName("driftThreshold")] decimal? DriftThreshold,
    [property: JsonPropertyName("minTriggerDays")] int? MinTriggerDays,
    [property: JsonPropertyName("isEnabled")] bool? IsEnabled,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CreateRebalanceScheduleRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("allocationPlanId")] Guid AllocationPlanId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("cronExpression")] string CronExpression,
    [property: JsonPropertyName("isEnabled")] bool IsEnabled = true,
    [property: JsonPropertyName("notes")] string? Notes = null);

public sealed record UpdateRebalanceScheduleRequest(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("cronExpression")] string? CronExpression,
    [property: JsonPropertyName("isEnabled")] bool? IsEnabled,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record WhatIfRebalanceRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("allocationPlanId")] Guid AllocationPlanId,
    [property: JsonPropertyName("includeDetails")] bool IncludeDetails = true);

// ============================================================
// Response / DTOs
// ============================================================

public sealed record RebalanceRunDto
{
    [JsonPropertyName("runId")]
    public Guid RunId { get; set; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("portfolioName")]
    public string PortfolioName { get; set; } = string.Empty;

    [JsonPropertyName("allocationPlanId")]
    public Guid AllocationPlanId { get; set; }

    [JsonPropertyName("allocationPlanName")]
    public string AllocationPlanName { get; set; } = string.Empty;

    [JsonPropertyName("triggerType")]
    public RebalanceTriggerType TriggerType { get; set; }

    [JsonPropertyName("status")]
    public RebalanceRunStatus Status { get; set; }

    [JsonPropertyName("totalDeviationBefore")]
    public decimal? TotalDeviationBefore { get; set; }

    [JsonPropertyName("totalDeviationAfter")]
    public decimal? TotalDeviationAfter { get; set; }

    [JsonPropertyName("totalPortfolioValue")]
    public decimal TotalPortfolioValue { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("totalOrders")]
    public int TotalOrders { get; set; }

    [JsonPropertyName("buyOrders")]
    public int BuyOrders { get; set; }

    [JsonPropertyName("sellOrders")]
    public int SellOrders { get; set; }

    [JsonPropertyName("estimatedTurnover")]
    public decimal EstimatedTurnover { get; set; }

    [JsonPropertyName("estimatedCost")]
    public decimal? EstimatedCost { get; set; }

    [JsonPropertyName("toleranceThreshold")]
    public decimal ToleranceThreshold { get; set; } = 5.0m;

    [JsonPropertyName("isWithinTolerance")]
    public bool IsWithinTolerance { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("createdBy")]
    public string CreatedBy { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("approvedBy")]
    public string? ApprovedBy { get; set; }

    [JsonPropertyName("approvedAt")]
    public DateTimeOffset? ApprovedAt { get; set; }

    [JsonPropertyName("executedBy")]
    public string? ExecutedBy { get; set; }

    [JsonPropertyName("executedAt")]
    public DateTimeOffset? ExecutedAt { get; set; }

    [JsonPropertyName("cancelledBy")]
    public string? CancelledBy { get; set; }

    [JsonPropertyName("cancelledAt")]
    public DateTimeOffset? CancelledAt { get; set; }

    [JsonPropertyName("cancelReason")]
    public string? CancelReason { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("orders")]
    public IReadOnlyList<RebalanceOrderDto> Orders { get; set; } = Array.Empty<RebalanceOrderDto>();
}

public sealed record RebalanceOrderDto
{
    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("runId")]
    public Guid RunId { get; set; }

    [JsonPropertyName("targetId")]
    public Guid? TargetId { get; set; }

    [JsonPropertyName("category")]
    public AllocationCategory Category { get; set; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }

    [JsonPropertyName("action")]
    public RebalanceAction Action { get; set; }

    [JsonPropertyName("currentPercentage")]
    public decimal CurrentPercentage { get; set; }

    [JsonPropertyName("targetPercentage")]
    public decimal TargetPercentage { get; set; }

    [JsonPropertyName("deviation")]
    public decimal Deviation { get; set; }

    [JsonPropertyName("currentValue")]
    public decimal CurrentValue { get; set; }

    [JsonPropertyName("targetValue")]
    public decimal TargetValue { get; set; }

    [JsonPropertyName("estimatedQuantity")]
    public decimal EstimatedQuantity { get; set; }

    [JsonPropertyName("estimatedPrice")]
    public decimal? EstimatedPrice { get; set; }

    [JsonPropertyName("estimatedValue")]
    public decimal EstimatedValue { get; set; }

    [JsonPropertyName("priority")]
    public RebalancePriority Priority { get; set; }

    [JsonPropertyName("isSelected")]
    public bool IsSelected { get; set; }

    [JsonPropertyName("isExecuted")]
    public bool IsExecuted { get; set; }

    [JsonPropertyName("executedOrderId")]
    public Guid? ExecutedOrderId { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed record RebalanceSummaryDto
{
    [JsonPropertyName("runId")]
    public Guid RunId { get; set; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("totalDeviationBefore")]
    public decimal TotalDeviationBefore { get; set; }

    [JsonPropertyName("totalDeviationAfter")]
    public decimal TotalDeviationAfter { get; set; }

    [JsonPropertyName("totalPortfolioValue")]
    public decimal TotalPortfolioValue { get; set; }

    [JsonPropertyName("estimatedTurnover")]
    public decimal EstimatedTurnover { get; set; }

    [JsonPropertyName("turnoverPercentage")]
    public decimal TurnoverPercentage { get; set; }

    [JsonPropertyName("totalTrades")]
    public int TotalTrades { get; set; }

    [JsonPropertyName("buyTrades")]
    public int BuyTrades { get; set; }

    [JsonPropertyName("sellTrades")]
    public int SellTrades { get; set; }

    [JsonPropertyName("totalBuyValue")]
    public decimal TotalBuyValue { get; set; }

    [JsonPropertyName("totalSellValue")]
    public decimal TotalSellValue { get; set; }

    [JsonPropertyName("netCashImpact")]
    public decimal NetCashImpact { get; set; }

    [JsonPropertyName("estimatedCost")]
    public decimal? EstimatedCost { get; set; }

    [JsonPropertyName("isWithinTolerance")]
    public bool IsWithinTolerance { get; set; }

    [JsonPropertyName("toleranceThreshold")]
    public decimal ToleranceThreshold { get; set; }

    [JsonPropertyName("status")]
    public RebalanceRunStatus Status { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed record RebalanceThresholdDto
{
    [JsonPropertyName("thresholdId")]
    public Guid ThresholdId { get; set; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("allocationTargetId")]
    public Guid? AllocationTargetId { get; set; }

    [JsonPropertyName("category")]
    public AllocationCategory? Category { get; set; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }

    [JsonPropertyName("driftThreshold")]
    public decimal DriftThreshold { get; set; }

    [JsonPropertyName("minTriggerDays")]
    public int? MinTriggerDays { get; set; }

    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; }

    [JsonPropertyName("lastTriggeredAt")]
    public DateTimeOffset? LastTriggeredAt { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed record RebalanceScheduleDto
{
    [JsonPropertyName("scheduleId")]
    public Guid ScheduleId { get; set; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("portfolioName")]
    public string PortfolioName { get; set; } = string.Empty;

    [JsonPropertyName("allocationPlanId")]
    public Guid AllocationPlanId { get; set; }

    [JsonPropertyName("allocationPlanName")]
    public string AllocationPlanName { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("cronExpression")]
    public string CronExpression { get; set; } = string.Empty;

    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; }

    [JsonPropertyName("lastRunAt")]
    public DateTimeOffset? LastRunAt { get; set; }

    [JsonPropertyName("lastRunStatus")]
    public string? LastRunStatus { get; set; }

    [JsonPropertyName("nextRunAt")]
    public DateTimeOffset? NextRunAt { get; set; }

    [JsonPropertyName("totalRuns")]
    public int TotalRuns { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed record WhatIfRebalanceResultDto
{
    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("allocationPlanId")]
    public Guid AllocationPlanId { get; set; }

    [JsonPropertyName("analysisDate")]
    public DateTimeOffset AnalysisDate { get; set; }

    [JsonPropertyName("totalPortfolioValue")]
    public decimal TotalPortfolioValue { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("totalDeviation")]
    public decimal TotalDeviation { get; set; }

    [JsonPropertyName("isWithinTolerance")]
    public bool IsWithinTolerance { get; set; }

    [JsonPropertyName("toleranceThreshold")]
    public decimal ToleranceThreshold { get; set; } = 5.0m;

    [JsonPropertyName("estimatedTurnover")]
    public decimal EstimatedTurnover { get; set; }

    [JsonPropertyName("turnoverPercentage")]
    public decimal TurnoverPercentage { get; set; }

    [JsonPropertyName("recommendations")]
    public IReadOnlyList<WhatIfRebalanceRecommendationDto> Recommendations { get; set; } = Array.Empty<WhatIfRebalanceRecommendationDto>();
}

public sealed record WhatIfRebalanceRecommendationDto
{
    [JsonPropertyName("targetId")]
    public Guid TargetId { get; set; }

    [JsonPropertyName("category")]
    public AllocationCategory Category { get; set; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }

    [JsonPropertyName("action")]
    public RebalanceAction Action { get; set; }

    [JsonPropertyName("currentPercentage")]
    public decimal CurrentPercentage { get; set; }

    [JsonPropertyName("targetPercentage")]
    public decimal TargetPercentage { get; set; }

    [JsonPropertyName("deviation")]
    public decimal Deviation { get; set; }

    [JsonPropertyName("currentValue")]
    public decimal CurrentValue { get; set; }

    [JsonPropertyName("targetValue")]
    public decimal TargetValue { get; set; }

    [JsonPropertyName("adjustmentAmount")]
    public decimal AdjustmentAmount { get; set; }

    [JsonPropertyName("priority")]
    public RebalancePriority Priority { get; set; }

    [JsonPropertyName("isWithinBounds")]
    public bool IsWithinBounds { get; set; }
}

// ============================================================
// Query DTOs
// ============================================================

public sealed record RebalanceRunQuery(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("allocationPlanId")] Guid? AllocationPlanId,
    [property: JsonPropertyName("status")] RebalanceRunStatus? Status,
    [property: JsonPropertyName("triggerType")] RebalanceTriggerType? TriggerType,
    [property: JsonPropertyName("createdBy")] string? CreatedBy,
    [property: JsonPropertyName("fromDate")] DateTimeOffset? FromDate,
    [property: JsonPropertyName("toDate")] DateTimeOffset? ToDate,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record RebalanceThresholdQuery(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("allocationTargetId")] Guid? AllocationTargetId,
    [property: JsonPropertyName("isEnabled")] bool? IsEnabled,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record RebalanceScheduleQuery(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("allocationPlanId")] Guid? AllocationPlanId,
    [property: JsonPropertyName("isEnabled")] bool? IsEnabled,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);
