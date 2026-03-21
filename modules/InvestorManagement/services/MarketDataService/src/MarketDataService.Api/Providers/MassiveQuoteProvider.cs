using MarketDataService.Api.Infrastructure;

namespace MarketDataService.Api.Providers;

internal sealed class MassiveQuoteProvider : IStockQuoteProvider
{
    private readonly IMassiveApiClient _client;
    private readonly IMassiveSnapshotAdapter _snapshotAdapter;
    private readonly IMassiveLastTradeAdapter _tradeAdapter;
    private readonly IMassiveLastQuoteAdapter _quoteAdapter;
    private readonly ILogger<MassiveQuoteProvider> _logger;
    private readonly MassiveProviderOptions _options;

    public MassiveQuoteProvider(
        IMassiveApiClient client,
        IMassiveSnapshotAdapter snapshotAdapter,
        IMassiveLastTradeAdapter tradeAdapter,
        IMassiveLastQuoteAdapter quoteAdapter,
        IConfiguration configuration,
        ILogger<MassiveQuoteProvider> logger)
    {
        _client = client;
        _snapshotAdapter = snapshotAdapter;
        _tradeAdapter = tradeAdapter;
        _quoteAdapter = quoteAdapter;
        _logger = logger;

        var provider = configuration.GetSection("MarketData:Provider").Get<ProviderOptions>() ?? new ProviderOptions();
        _options = provider.Massive ?? new MassiveProviderOptions();
    }

    public string ProviderName => "massive";

    public async Task<IReadOnlyList<ProviderQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var normalizedSymbols = symbols
            .Select(s => (s ?? string.Empty).Trim().ToUpperInvariant())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedSymbols.Count == 0) return Array.Empty<ProviderQuote>();

        var batchSize = Math.Clamp(_options.SnapshotBatchSize, 1, 250);
        var merged = new Dictionary<string, ProviderQuote>(StringComparer.OrdinalIgnoreCase);
        var fallbackCandidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var batch in Chunk(normalizedSymbols, batchSize))
        {
            using var snapshotResponse = await _client.GetSnapshotAsync(batch, ct);
            if (!snapshotResponse.IsSuccess || snapshotResponse.Document is null)
            {
                _logger.LogWarning(
                    "Massive snapshot batch failed for {Count} symbols. status={StatusCode}",
                    batch.Count,
                    snapshotResponse.StatusCode);
                foreach (var s in batch) fallbackCandidates.Add(s);
                continue;
            }

            var adapted = _snapshotAdapter.Adapt(snapshotResponse.Document.RootElement);
            foreach (var quote in adapted.Quotes)
            {
                merged[quote.Symbol] = quote;
            }

            foreach (var s in batch)
            {
                if (!merged.ContainsKey(s))
                {
                    fallbackCandidates.Add(s);
                }
            }

            foreach (var failed in adapted.FailedSymbols)
            {
                fallbackCandidates.Add(failed);
            }
        }

        if (_options.EnablePerSymbolFallback && fallbackCandidates.Count > 0)
        {
            _logger.LogInformation(
                "Massive fallback started for {Count} symbols after snapshot polling.",
                fallbackCandidates.Count);

            foreach (var symbol in fallbackCandidates)
            {
                var fallbackQuote = await FetchPerSymbolFallbackAsync(symbol, ct);
                if (fallbackQuote is not null)
                {
                    if (!merged.ContainsKey(symbol))
                    {
                        merged[symbol] = fallbackQuote;
                    }
                }
            }
        }

        return merged.Values.ToList();
    }

    private async Task<ProviderQuote?> FetchPerSymbolFallbackAsync(string symbol, CancellationToken ct)
    {
        MassiveLastTradeData? trade = null;
        MassiveLastQuoteData? quote = null;

        using (var tradeResponse = await _client.GetLastTradeAsync(symbol, ct))
        {
            if (tradeResponse.IsSuccess && tradeResponse.Document is not null)
            {
                trade = _tradeAdapter.Adapt(tradeResponse.Document.RootElement, symbol);
            }
        }

        using (var quoteResponse = await _client.GetLastQuoteAsync(symbol, ct))
        {
            if (quoteResponse.IsSuccess && quoteResponse.Document is not null)
            {
                quote = _quoteAdapter.Adapt(quoteResponse.Document.RootElement, symbol);
            }
        }

        if (trade is null) return null;

        var providerTs = trade.ProviderTsUtc ?? quote?.ProviderTsUtc;
        return new ProviderQuote(
            Symbol: symbol,
            LastPrice: trade.LastPrice,
            ProviderTsUtc: providerTs,
            Bid: quote?.Bid,
            Ask: quote?.Ask,
            Volume: null,
            Currency: "USD",
            Sequence: trade.Sequence);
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
