using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

public sealed record PortfolioAnalyticsRequestDto(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("startDate")] DateTimeOffset? StartDate,
    [property: JsonPropertyName("endDate")] DateTimeOffset? EndDate,
    [property: JsonPropertyName("includePositions")] bool IncludePositions = true);

public sealed record PortfolioAnalyticsResponseDto(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("calculationDate")] DateTimeOffset CalculationDate,
    [property: JsonPropertyName("period")] AnalyticsPeriodDto Period,
    [property: JsonPropertyName("valuation")] PortfolioValuationDto Valuation,
    [property: JsonPropertyName("performance")] PortfolioPerformanceDto Performance,
    [property: JsonPropertyName("riskMetrics")] PortfolioRiskMetricsDto RiskMetrics,
    [property: JsonPropertyName("positions")] IReadOnlyList<PositionAnalyticsDto> Positions);

public sealed record AnalyticsPeriodDto(
    [property: JsonPropertyName("startDate")] DateTimeOffset StartDate,
    [property: JsonPropertyName("endDate")] DateTimeOffset EndDate,
    [property: JsonPropertyName("daysInPeriod")] int DaysInPeriod);

public sealed record PortfolioValuationDto(
    [property: JsonPropertyName("currentValue")] decimal CurrentValue,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("asOf")] DateTimeOffset AsOf,
    [property: JsonPropertyName("costBasis")] decimal CostBasis,
    [property: JsonPropertyName("unrealizedPnL")] decimal UnrealizedPnL,
    [property: JsonPropertyName("unrealizedPnLPercentage")] decimal UnrealizedPnLPercentage);

public sealed record PortfolioPerformanceDto(
    [property: JsonPropertyName("totalReturn")] decimal TotalReturn,
    [property: JsonPropertyName("totalReturnPercentage")] decimal TotalReturnPercentage,
    [property: JsonPropertyName("timeWeightedReturn")] decimal? TimeWeightedReturn,
    [property: JsonPropertyName("timeWeightedReturnAnnualized")] decimal? TimeWeightedReturnAnnualized,
    [property: JsonPropertyName("realizedPnL")] decimal RealizedPnL,
    [property: JsonPropertyName("realizedPnLPercentage")] decimal RealizedPnLPercentage,
    [property: JsonPropertyName("dividends")] decimal Dividends,
    [property: JsonPropertyName("fees")] decimal Fees);

public sealed record PortfolioRiskMetricsDto(
    [property: JsonPropertyName("concentrationTop5")] decimal ConcentrationTop5,
    [property: JsonPropertyName("volatility30d")] decimal? Volatility30d,
    [property: JsonPropertyName("beta")] decimal? Beta,
    [property: JsonPropertyName("sharpeRatio")] decimal? SharpeRatio,
    [property: JsonPropertyName("maxDrawdown")] decimal? MaxDrawdown,
    [property: JsonPropertyName("var95")] decimal? Var95);

public sealed record PositionAnalyticsDto(
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("avgCost")] decimal AvgCost,
    [property: JsonPropertyName("currentPrice")] decimal CurrentPrice,
    [property: JsonPropertyName("currentValue")] decimal CurrentValue,
    [property: JsonPropertyName("weight")] decimal Weight,
    [property: JsonPropertyName("unrealizedPnL")] decimal UnrealizedPnL,
    [property: JsonPropertyName("unrealizedPnLPercentage")] decimal UnrealizedPnLPercentage,
    [property: JsonPropertyName("realizedPnL")] decimal RealizedPnL,
    [property: JsonPropertyName("daysHeld")] int? DaysHeld,
    [property: JsonPropertyName("contributionToReturn")] decimal ContributionToReturn);

public sealed record PortfolioSnapshotDto(
    [property: JsonPropertyName("snapshotId")] Guid SnapshotId,
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("snapshotDate")] DateTimeOffset SnapshotDate,
    [property: JsonPropertyName("totalValue")] decimal TotalValue,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("costBasis")] decimal CostBasis,
    [property: JsonPropertyName("unrealizedPnL")] decimal UnrealizedPnL,
    [property: JsonPropertyName("realizedPnL")] decimal RealizedPnL,
    [property: JsonPropertyName("cashBalance")] decimal CashBalance,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt);

public sealed record CreateSnapshotRequestDto(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("snapshotDate")] DateTimeOffset? SnapshotDate,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record SnapshotQueryDto(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("fromDate")] DateTimeOffset? FromDate,
    [property: JsonPropertyName("toDate")] DateTimeOffset? ToDate,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);