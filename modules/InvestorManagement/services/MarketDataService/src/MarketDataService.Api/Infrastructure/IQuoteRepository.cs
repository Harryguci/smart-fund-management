namespace MarketDataService.Api.Infrastructure;

internal interface IQuoteRepository
{
    Task InsertQuoteAsync(NormalizedQuote quote, Guid ingestId, CancellationToken ct);

    Task<NormalizedQuote?> GetLatestQuoteAsync(string symbol, CancellationToken ct);

    Task<IReadOnlyList<NormalizedQuote>> GetQuoteHistoryAsync(
        string symbol,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int limit,
        CancellationToken ct);

    /// <summary>For each pair, returns the latest quote strictly before BeforeUtc, or null if none.</summary>
    Task<IReadOnlyDictionary<string, NormalizedQuote?>> GetPriorQuotesBeforeAsync(
        IReadOnlyList<(string Symbol, DateTimeOffset BeforeUtc)> keys,
        CancellationToken ct);
}

