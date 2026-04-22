using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AllocationPlanStatus
{
    Draft,
    Active,
    Archived,
    Rebalanced
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AllocationCategory
{
    Equity,
    FixedIncome,
    Cash,
    Alternative,
    Commodity,
    RealEstate,
    Crypto
}

public sealed record CreateAllocationPlanRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("targetDate")] DateTimeOffset? TargetDate,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record UpdateAllocationPlanRequest(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("targetDate")] DateTimeOffset? TargetDate,
    [property: JsonPropertyName("status")] AllocationPlanStatus? Status,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record AddAllocationTargetRequest(
    [property: JsonPropertyName("category")] AllocationCategory Category,
    [property: JsonPropertyName("symbol")] string? Symbol,
    [property: JsonPropertyName("targetPercentage")] decimal TargetPercentage,
    [property: JsonPropertyName("minPercentage")] decimal? MinPercentage,
    [property: JsonPropertyName("maxPercentage")] decimal? MaxPercentage,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record UpdateAllocationTargetRequest(
    [property: JsonPropertyName("targetPercentage")] decimal? TargetPercentage,
    [property: JsonPropertyName("minPercentage")] decimal? MinPercentage,
    [property: JsonPropertyName("maxPercentage")] decimal? MaxPercentage,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record RunAllocationAnalysisRequest(
    [property: JsonPropertyName("analysisDate")] DateTimeOffset? AnalysisDate,
    [property: JsonPropertyName("includeRecommendations")] bool IncludeRecommendations = true);

public sealed record AllocationPlanDto
{
    [JsonPropertyName("planId")]
    public Guid PlanId { get; set; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("status")]
    public AllocationPlanStatus Status { get; set; }

    [JsonPropertyName("targetDate")]
    public DateTimeOffset? TargetDate { get; set; }

    [JsonPropertyName("currentDeviation")]
    public decimal? CurrentDeviation { get; set; }

    [JsonPropertyName("totalTargetPercentage")]
    public decimal TotalTargetPercentage { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("createdBy")]
    public string CreatedBy { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("targets")]
    public IReadOnlyList<AllocationTargetDto> Targets { get; set; } = Array.Empty<AllocationTargetDto>();
}

public sealed record AllocationTargetDto
{
    [JsonPropertyName("targetId")]
    public Guid TargetId { get; set; }

    [JsonPropertyName("planId")]
    public Guid PlanId { get; set; }

    [JsonPropertyName("category")]
    public AllocationCategory Category { get; set; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }

    [JsonPropertyName("targetPercentage")]
    public decimal TargetPercentage { get; set; }

    [JsonPropertyName("minPercentage")]
    public decimal? MinPercentage { get; set; }

    [JsonPropertyName("maxPercentage")]
    public decimal? MaxPercentage { get; set; }

    [JsonPropertyName("currentPercentage")]
    public decimal? CurrentPercentage { get; set; }

    [JsonPropertyName("deviation")]
    public decimal? Deviation { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed record AllocationAnalysisDto
{
    [JsonPropertyName("analysisId")]
    public Guid AnalysisId { get; set; }

    [JsonPropertyName("planId")]
    public Guid PlanId { get; set; }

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
    public decimal ToleranceThreshold { get; set; } = 5.0m; // 5% default

    [JsonPropertyName("targetAllocations")]
    public IReadOnlyList<AllocationTargetAnalysisDto> TargetAllocations { get; set; } = Array.Empty<AllocationTargetAnalysisDto>();

    [JsonPropertyName("recommendedActions")]
    public IReadOnlyList<AllocationRecommendationDto>? RecommendedActions { get; set; }

    [JsonPropertyName("recommendationsJson")]
    public string? RecommendationsJson { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed record AllocationTargetAnalysisDto
{
    [JsonPropertyName("targetId")]
    public Guid TargetId { get; set; }

    [JsonPropertyName("category")]
    public AllocationCategory Category { get; set; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }

    [JsonPropertyName("targetPercentage")]
    public decimal TargetPercentage { get; set; }

    [JsonPropertyName("currentPercentage")]
    public decimal CurrentPercentage { get; set; }

    [JsonPropertyName("currentValue")]
    public decimal CurrentValue { get; set; }

    [JsonPropertyName("targetValue")]
    public decimal TargetValue { get; set; }

    [JsonPropertyName("deviation")]
    public decimal Deviation { get; set; }

    [JsonPropertyName("deviationAmount")]
    public decimal DeviationAmount { get; set; }

    [JsonPropertyName("isWithinBounds")]
    public bool IsWithinBounds { get; set; }

    [JsonPropertyName("rebalancePriority")]
    public int RebalancePriority { get; set; } // 1 = highest priority
}

public sealed record AllocationRecommendationDto
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty; // "BUY", "SELL", "HOLD"

    [JsonPropertyName("category")]
    public AllocationCategory Category { get; set; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }

    [JsonPropertyName("currentPercentage")]
    public decimal CurrentPercentage { get; set; }

    [JsonPropertyName("targetPercentage")]
    public decimal TargetPercentage { get; set; }

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("percentage")]
    public decimal Percentage { get; set; }

    [JsonPropertyName("estimatedCost")]
    public decimal? EstimatedCost { get; set; }

    [JsonPropertyName("priority")]
    public int Priority { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }
}

public sealed record AllocationPlanQuery(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("status")] AllocationPlanStatus? Status,
    [property: JsonPropertyName("includeTargets")] bool IncludeTargets = true,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record AllocationAnalysisQuery(
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("fromDate")] DateTimeOffset? FromDate,
    [property: JsonPropertyName("toDate")] DateTimeOffset? ToDate,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 20);