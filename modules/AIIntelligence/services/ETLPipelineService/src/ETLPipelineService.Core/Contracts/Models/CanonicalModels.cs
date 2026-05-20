namespace ETLPipelineService.Core.Contracts.Models;

public record SourceRecordMetadata
{
    public string SourceSystem { get; init; } = "unknown";
    public string SourceEntity { get; init; } = "unknown";
    public string SourceVersion { get; init; } = "unknown";
    public DateTime SourceTimestamp { get; init; } = DateTime.MinValue;
    public DateTime IngestedAt { get; init; } = DateTime.UtcNow;
    public string? CorrelationId { get; init; }
    public string? TenantId { get; init; }
    public string? FundId { get; init; }
    public string? ExternalId { get; init; }
    public string? RecordHash { get; init; }

    /// <summary>Optional validation notes for downstream RAG consumers (ETL lineage, not business commentary).</summary>
    public string[]? DataQualityNotes { get; init; }
}

public record MarketBarSnapshot
{
    public string TenantId { get; init; } = string.Empty;
    public string Symbol { get; init; } = string.Empty;
    public string Exchange { get; init; } = string.Empty;
    public DateOnly BarDate { get; init; }
    public decimal OpenPrice { get; init; }
    public decimal HighPrice { get; init; }
    public decimal LowPrice { get; init; }
    public decimal ClosePrice { get; init; }
    public long? Volume { get; init; }
    public string? Currency { get; init; }
    public SourceRecordMetadata Source { get; init; } = new();
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

public record NewsArticleSnapshot
{
    public string TenantId { get; init; } = string.Empty;
    public string SourceName { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Summary { get; init; }
    public string? Content { get; init; }
    public string? Author { get; init; }
    public string[] Tickers { get; init; } = [];
    public string[] Tags { get; init; } = [];
    public DateTime? PublishedAt { get; init; }
    public DateTime CrawledAt { get; init; }
    public SourceRecordMetadata Source { get; init; } = new();
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

public record FundSnapshot
{
    public string TenantId { get; init; } = string.Empty;
    public string FundId { get; init; } = string.Empty;
    public DateOnly SnapshotDate { get; init; }
    public string SnapshotGranularity { get; init; } = "daily";
    public decimal? Nav { get; init; }
    public decimal? Aum { get; init; }
    public decimal? DailyReturn { get; init; }
    public decimal? WeekToDateReturn { get; init; }
    public decimal? MonthToDateReturn { get; init; }
    public decimal? NetFundFlow { get; init; }
    public decimal? SubscriptionAmount { get; init; }
    public decimal? RedemptionAmount { get; init; }
    public decimal? CashRatio { get; init; }
    public decimal? TopHoldingsConcentration { get; init; }
    public decimal? UnrealizedPnl { get; init; }
    public decimal? RealizedPnl { get; init; }
    public string[] RiskFlags { get; init; } = [];
    public SourceRecordMetadata Source { get; init; } = new();
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

public record InvestorCohortSnapshot
{
    public string TenantId { get; init; } = string.Empty;
    public string FundId { get; init; } = string.Empty;
    public string CohortId { get; init; } = string.Empty;
    public string CohortName { get; init; } = string.Empty;
    public DateOnly SnapshotDate { get; init; }
    public int InvestorCount { get; init; }
    public int ActiveInvestorCount { get; init; }
    public int NewInvestorCount { get; init; }
    public int RetainedInvestorCount { get; init; }
    public decimal? AverageTicketSize { get; init; }
    public decimal? NetFundFlow { get; init; }
    public int SubscriptionCount { get; init; }
    public int RedemptionCount { get; init; }
    public string? ComplianceSummaryJson { get; init; }
    public SourceRecordMetadata Source { get; init; } = new();
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

public record PortfolioSnapshot
{
    public string TenantId { get; init; } = string.Empty;
    public string FundId { get; init; } = string.Empty;
    public DateOnly SnapshotDate { get; init; }
    public string AssetClass { get; init; } = string.Empty;
    public int PositionCount { get; init; }
    public decimal? MarketValue { get; init; }
    public decimal? CostBasis { get; init; }
    public decimal? UnrealizedPnl { get; init; }
    public decimal? RealizedPnl { get; init; }
    public decimal? ExposurePercent { get; init; }
    public decimal? ConcentrationRisk { get; init; }
    public string? TopHoldingsJson { get; init; }
    public SourceRecordMetadata Source { get; init; } = new();
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

public record SentimentSnapshot
{
    public string TenantId { get; init; } = string.Empty;
    public string TargetType { get; init; } = string.Empty;
    public string TargetId { get; init; } = string.Empty;
    public DateOnly SnapshotDate { get; init; }
    public decimal? SentimentScore { get; init; }
    public int SentimentCount { get; init; }
    public decimal? Confidence { get; init; }
    public int SourceCount { get; init; }
    public int PositiveMentionCount { get; init; }
    public int NegativeMentionCount { get; init; }
    public int NeutralMentionCount { get; init; }
    public string? SummaryText { get; init; }
    public SourceRecordMetadata Source { get; init; } = new();
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

public record NarrativeDocument
{
    public string DocumentKey { get; init; } = string.Empty;
    public string TenantId { get; init; } = string.Empty;
    public string FundId { get; init; } = string.Empty;
    public string DocumentType { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    /// <summary>Short retrieval-friendly digest (also used for semantic ranking in FinancialRAGService).</summary>
    public string? SummaryText { get; init; }
    public string Body { get; init; } = string.Empty;
    public string? Language { get; init; }
    public string[] Tags { get; init; } = [];
    public DateTime? PublishedAt { get; init; }
    public DateTime? EffectiveFrom { get; init; }
    public DateTime? EffectiveTo { get; init; }
    public SourceRecordMetadata Source { get; init; } = new();
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

public sealed record FundBalancePipelineRequest
{
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public bool UseWatermark { get; init; } = true;
    public string ProviderName { get; init; } = "db";
    public string WatermarkType { get; init; } = "snapshot_date";
}
