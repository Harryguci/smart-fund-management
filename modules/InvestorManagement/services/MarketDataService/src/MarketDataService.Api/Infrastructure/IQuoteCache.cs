namespace MarketDataService.Api.Infrastructure;

internal interface IQuoteCache
{
    Task<NormalizedQuote?> GetLatestAsync(string symbol, CancellationToken ct);

    Task SetLatestAsync(NormalizedQuote quote, CancellationToken ct);
}

