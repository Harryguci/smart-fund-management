namespace MarketDataService.Api.Providers;

internal sealed record ProviderQuote(
    string Symbol,
    decimal LastPrice,
    DateTimeOffset? ProviderTsUtc,
    decimal? Bid = null,
    decimal? Ask = null,
    long? Volume = null,
    string Currency = "USD",
    long? Sequence = null
);

internal interface IStockQuoteProvider
{
    string ProviderName { get; }

    Task<IReadOnlyList<ProviderQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct);
}

