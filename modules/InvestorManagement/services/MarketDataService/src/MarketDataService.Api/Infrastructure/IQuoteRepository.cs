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
}

