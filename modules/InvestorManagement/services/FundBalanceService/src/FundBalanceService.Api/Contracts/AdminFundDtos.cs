using System.Text.Json.Serialization;

namespace FundBalanceService.Api.Contracts;

public sealed record FundSummaryDto
{
    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("name")]
    public string Name { get; init; } = default!;

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = default!;

    [JsonPropertyName("nav")]
    public decimal Nav { get; init; }

    [JsonPropertyName("navDate")]
    public DateTimeOffset NavDate { get; init; }

    [JsonPropertyName("aum")]
    public decimal Aum { get; init; }

    [JsonPropertyName("aumChange1d")]
    public decimal? AumChange1d { get; init; }

    [JsonPropertyName("cashPercentage")]
    public decimal? CashPercentage { get; init; }

    [JsonPropertyName("investorCount")]
    public int? InvestorCount { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = "active";
}

public sealed record FundDetailsDto
{
    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("name")]
    public string Name { get; init; } = default!;

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = default!;

    [JsonPropertyName("nav")]
    public decimal Nav { get; init; }

    [JsonPropertyName("navDate")]
    public DateTimeOffset NavDate { get; init; }

    [JsonPropertyName("aum")]
    public decimal Aum { get; init; }

    [JsonPropertyName("aumChange1d")]
    public decimal? AumChange1d { get; init; }

    [JsonPropertyName("cashPercentage")]
    public decimal? CashPercentage { get; init; }

    [JsonPropertyName("investorCount")]
    public int? InvestorCount { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = "active";

    [JsonPropertyName("isDeleted")]
    public bool IsDeleted { get; init; }

    [JsonPropertyName("createdAtUtc")]
    public DateTimeOffset CreatedAtUtc { get; init; }

    [JsonPropertyName("createdBy")]
    public Guid? CreatedBy { get; init; }

    [JsonPropertyName("updatedAtUtc")]
    public DateTimeOffset? UpdatedAtUtc { get; init; }

    [JsonPropertyName("updatedBy")]
    public Guid? UpdatedBy { get; init; }

    [JsonPropertyName("deletedAtUtc")]
    public DateTimeOffset? DeletedAtUtc { get; init; }

    [JsonPropertyName("deletedBy")]
    public Guid? DeletedBy { get; init; }
}

public sealed record CreateFundRequestDto
{
    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("name")]
    public string Name { get; init; } = default!;

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "VND";

    [JsonPropertyName("nav")]
    public decimal? Nav { get; init; }

    [JsonPropertyName("navDate")]
    public DateTimeOffset? NavDate { get; init; }

    [JsonPropertyName("aum")]
    public decimal? Aum { get; init; }

    [JsonPropertyName("aumChange1d")]
    public decimal? AumChange1d { get; init; }

    [JsonPropertyName("cashPercentage")]
    public decimal? CashPercentage { get; init; }

    [JsonPropertyName("investorCount")]
    public int? InvestorCount { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }
}

public sealed record UpdateFundRequestDto
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("currency")]
    public string? Currency { get; init; }

    [JsonPropertyName("nav")]
    public decimal? Nav { get; init; }

    [JsonPropertyName("navDate")]
    public DateTimeOffset? NavDate { get; init; }

    [JsonPropertyName("aum")]
    public decimal? Aum { get; init; }

    [JsonPropertyName("aumChange1d")]
    public decimal? AumChange1d { get; init; }

    [JsonPropertyName("cashPercentage")]
    public decimal? CashPercentage { get; init; }

    [JsonPropertyName("investorCount")]
    public int? InvestorCount { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }
}

public sealed record FundFlowEntryDto
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = default!;

    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("fundName")]
    public string FundName { get; init; } = default!;

    [JsonPropertyName("type")]
    public string Type { get; init; } = default!;

    [JsonPropertyName("amount")]
    public decimal Amount { get; init; }

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = default!;

    [JsonPropertyName("investorName")]
    public string? InvestorName { get; init; }

    [JsonPropertyName("channel")]
    public string? Channel { get; init; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed record NetFlowsOverviewDto
{
    [JsonPropertyName("asOfDate")]
    public DateTimeOffset AsOfDate { get; init; }

    [JsonPropertyName("todayNetFlow")]
    public decimal TodayNetFlow { get; init; }

    [JsonPropertyName("last7DaysNetFlow")]
    public decimal Last7DaysNetFlow { get; init; }

    [JsonPropertyName("totalSubscriptionsToday")]
    public decimal TotalSubscriptionsToday { get; init; }

    [JsonPropertyName("totalRedemptionsToday")]
    public decimal TotalRedemptionsToday { get; init; }
}

public sealed record FundFlowsQuery
{
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public string? FundId { get; init; }
    public string? TransactionType { get; init; }
    public string? Channel { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 100;
}

#region NAV History DTOs

public sealed record NavHistoryEntryDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; init; }

    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("calculationDate")]
    public DateTimeOffset CalculationDate { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = default!;

    [JsonPropertyName("totalAssets")]
    public decimal TotalAssets { get; init; }

    [JsonPropertyName("totalLiabilities")]
    public decimal TotalLiabilities { get; init; }

    [JsonPropertyName("outstandingShares")]
    public long OutstandingShares { get; init; }

    [JsonPropertyName("navPerShare")]
    public decimal NavPerShare { get; init; }

    [JsonPropertyName("calculatedAtUtc")]
    public DateTimeOffset CalculatedAtUtc { get; init; }
}

public sealed record NavHistoryQueryDto
{
    [JsonPropertyName("fromDate")]
    public DateTime? FromDate { get; init; }

    [JsonPropertyName("toDate")]
    public DateTime? ToDate { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; } = 1;

    [JsonPropertyName("pageSize")]
    public int PageSize { get; init; } = 20;
}

public sealed record NavTriggerRequestDto
{
    [JsonPropertyName("tradingDate")]
    public DateTime TradingDate { get; init; }
}

#endregion

#region Fund Flow Analytics DTOs

public sealed record DailyFlowPointDto
{
    [JsonPropertyName("date")]
    public DateOnly Date { get; init; }

    [JsonPropertyName("subscriptions")]
    public decimal Subscriptions { get; init; }

    [JsonPropertyName("redemptions")]
    public decimal Redemptions { get; init; }

    [JsonPropertyName("netFlow")]
    public decimal NetFlow { get; init; }
}

public sealed record FundFlowAnalyticsDto
{
    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("todayNetFlow")]
    public decimal TodayNetFlow { get; init; }

    [JsonPropertyName("weekNetFlow")]
    public decimal WeekNetFlow { get; init; }

    [JsonPropertyName("monthNetFlow")]
    public decimal MonthNetFlow { get; init; }

    [JsonPropertyName("ytdNetFlow")]
    public decimal YtdNetFlow { get; init; }

    [JsonPropertyName("dailyBreakdown")]
    public List<DailyFlowPointDto> DailyBreakdown { get; init; } = new();
}

#endregion

#region Admin Dashboard DTOs

public sealed record DashboardChartDataPointDto
{
    [JsonPropertyName("date")]
    public DateOnly Date { get; init; }

    [JsonPropertyName("totalAum")]
    public decimal TotalAum { get; init; }
}

#endregion
