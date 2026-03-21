using MarketDataService.Api.Infrastructure;

namespace MarketDataService.Api.Providers;

internal sealed class AlphaVantageQuoteProvider : IStockQuoteProvider
{
    private readonly IAlphaVantageApiClient _client;
    private readonly IAlphaVantageGlobalQuoteAdapter _globalQuoteAdapter;
    private readonly IAlphaVantageBulkQuotesAdapter _bulkQuotesAdapter;
    private readonly ILogger<AlphaVantageQuoteProvider> _logger;
    private readonly AlphaVantageProviderOptions _options;

    public AlphaVantageQuoteProvider(
        IAlphaVantageApiClient client,
        IAlphaVantageGlobalQuoteAdapter globalQuoteAdapter,
        IAlphaVantageBulkQuotesAdapter bulkQuotesAdapter,
        IConfiguration configuration,
        ILogger<AlphaVantageQuoteProvider> logger)
    {
        _client = client;
        _globalQuoteAdapter = globalQuoteAdapter;
        _bulkQuotesAdapter = bulkQuotesAdapter;
        _logger = logger;

        var provider = configuration.GetSection("MarketData:Provider").Get<ProviderOptions>() ?? new ProviderOptions();
        _options = provider.AlphaVantage ?? new AlphaVantageProviderOptions();
    }

    public string ProviderName => "alphavantage";

    public async Task<IReadOnlyList<ProviderQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var normalizedSymbols = symbols
            .Select(s => (s ?? string.Empty).Trim().ToUpperInvariant())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedSymbols.Count == 0) return Array.Empty<ProviderQuote>();

        var quoteFunction = (_options.QuoteFunction ?? string.Empty).Trim().ToUpperInvariant();
        if (quoteFunction == "REALTIME_BULK_QUOTES")
        {
            return await GetBulkQuotesAsync(normalizedSymbols, ct);
        }

        return await GetGlobalQuotesAsync(normalizedSymbols, ct);
    }

    private async Task<IReadOnlyList<ProviderQuote>> GetGlobalQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var results = new List<ProviderQuote>(symbols.Count);
        var delayMs = Math.Max(0, _options.MinDelayBetweenRequestsMs);

        for (var i = 0; i < symbols.Count; i++)
        {
            var symbol = symbols[i];
            using var response = await _client.GetGlobalQuoteAsync(symbol, ct);
            if (!response.IsSuccess || response.Document is null)
            {
                _logger.LogWarning(
                    "Alpha Vantage GLOBAL_QUOTE failed for {Symbol}. status={StatusCode}",
                    symbol,
                    response.StatusCode);
            }
            else
            {
                var quote = _globalQuoteAdapter.Adapt(response.Document.RootElement);
                if (quote is not null)
                {
                    results.Add(quote);
                }
            }

            if (delayMs > 0 && i < symbols.Count - 1)
            {
                await Task.Delay(delayMs, ct);
            }
        }

        return results;
    }

    private async Task<IReadOnlyList<ProviderQuote>> GetBulkQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var maxPerRequest = Math.Clamp(_options.BulkMaxSymbolsPerRequest, 1, 100);
        var merged = new Dictionary<string, ProviderQuote>(StringComparer.OrdinalIgnoreCase);
        foreach (var batch in Chunk(symbols, maxPerRequest))
        {
            using var response = await _client.GetRealtimeBulkQuotesAsync(batch, ct);
            if (!response.IsSuccess || response.Document is null)
            {
                _logger.LogWarning(
                    "Alpha Vantage REALTIME_BULK_QUOTES failed for batch size {Count}. status={StatusCode}",
                    batch.Count,
                    response.StatusCode);
                continue;
            }

            var adapted = _bulkQuotesAdapter.Adapt(response.Document.RootElement);
            foreach (var quote in adapted)
            {
                merged[quote.Symbol] = quote;
            }
        }

        return merged.Values.ToList();
    }

    private static IEnumerable<IReadOnlyList<string>> Chunk(IReadOnlyList<string> symbols, int size)
    {
        for (var i = 0; i < symbols.Count; i += size)
        {
            var count = Math.Min(size, symbols.Count - i);
            var chunk = new List<string>(count);
            for (var j = 0; j < count; j++)
            {
                chunk.Add(symbols[i + j]);
            }

            yield return chunk;
        }
    }
}
