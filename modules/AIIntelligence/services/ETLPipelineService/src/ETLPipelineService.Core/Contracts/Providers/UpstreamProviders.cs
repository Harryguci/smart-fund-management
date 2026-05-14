using ETLPipelineService.Core.Contracts.Models;

namespace ETLPipelineService.Core.Contracts.Providers;

public interface IMarketDataProvider
{
    IAsyncEnumerable<MarketBarSnapshot> GetMarketBarsAsync(
        string? tenantId = null,
        string? symbol = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}

public interface INewsProvider
{
    IAsyncEnumerable<NewsArticleSnapshot> GetNewsAsync(
        string? tenantId = null,
        string? fundId = null,
        string? ticker = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}

public interface IFundBalanceProvider
{
    IAsyncEnumerable<FundSnapshot> GetFundSnapshotsAsync(
        string? tenantId = null,
        string? fundId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}

public interface IInvestorCohortProvider
{
    IAsyncEnumerable<InvestorCohortSnapshot> GetInvestorCohortSnapshotsAsync(
        string? tenantId = null,
        string? fundId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}

public interface IInvestorProfileProvider
{
    IAsyncEnumerable<InvestorCohortSnapshot> GetInvestorCohortSnapshotsAsync(
        string? tenantId = null,
        string? fundId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}

public interface ITradingProvider
{
    IAsyncEnumerable<PortfolioSnapshot> GetPortfolioSnapshotsAsync(
        string? tenantId = null,
        string? fundId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}

public interface ISentimentProvider
{
    IAsyncEnumerable<SentimentSnapshot> GetSentimentSnapshotsAsync(
        string? tenantId = null,
        string? targetType = null,
        string? targetId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}

public interface INarrativeDocumentProvider
{
    IAsyncEnumerable<NarrativeDocument> GetNarrativeDocumentsAsync(
        string? tenantId = null,
        string? fundId = null,
        string? documentType = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}
