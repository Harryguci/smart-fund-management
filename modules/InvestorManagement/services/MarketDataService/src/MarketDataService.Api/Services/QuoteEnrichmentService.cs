using MarketDataService.Api.Contracts;
using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using Microsoft.Extensions.Options;

namespace MarketDataService.Api.Services;

internal sealed class QuoteEnrichmentService
{
    private readonly MarketDataOptions _options;

    public QuoteEnrichmentService(IOptions<MarketDataOptions> options)
    {
        _options = options.Value;
    }

    public async Task<IReadOnlyList<QuoteDto>> BuildEnrichedQuotesAsync(
        IReadOnlyList<string> symbols,
        IQuoteCache cache,
        IQuoteRepository repo,
        IPriceOverrideRepository overrides,
        IStockQuoteProvider provider,
        CancellationToken ct)
    {
        var symList = symbols.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var ovMap = await overrides.GetOverridePricesForSymbolsAsync(symList, ct);
        var resolved = new List<(string Sym, NormalizedQuote? Latest)>();
        var missingSymbols = new List<string>();

        foreach (var s in symList)
        {
            var cached = await cache.GetLatestAsync(s, ct);
            var latest = cached ?? await repo.GetLatestQuoteAsync(s, ct);

            var isValidMarketQuote = latest is not null && latest.LastPrice > 0 && latest.ProviderTsUtc.HasValue;

            if (isValidMarketQuote || ovMap.ContainsKey(s))
            {
                resolved.Add((s, isValidMarketQuote ? latest : null));
                continue;
            }

            if (latest is not null && !_options.AllowProviderFallbackOnRead)
            {
                resolved.Add((s, latest));
                continue;
            }

            missingSymbols.Add(s);
        }

        if (missingSymbols.Count > 0 && _options.AllowProviderFallbackOnRead)
        {
            var providerQuotes = await provider.GetQuotesAsync(missingSymbols, ct);
            if (providerQuotes.Count > 0)
            {
                var ingestId = Guid.NewGuid();
                var ingestedAt = DateTimeOffset.UtcNow;

                foreach (var quote in providerQuotes)
                {
                    var providerTsUtc = quote.ProviderTsUtc?.ToUniversalTime() ?? ingestedAt;
                    var normalized = new NormalizedQuote
                    {
                        Symbol = NormalizeSymbol(quote.Symbol),
                        Currency = QuoteDtoMapper.ResolveCurrency(quote.Symbol, quote.Currency, provider.ProviderName),
                        LastPrice = quote.LastPrice,
                        Bid = quote.Bid,
                        Ask = quote.Ask,
                        Volume = quote.Volume,
                        TsUtc = providerTsUtc,
                        ProviderTsUtc = providerTsUtc,
                        Provider = provider.ProviderName,
                        Sequence = quote.Sequence
                    };

                    await cache.SetLatestAsync(normalized, ct);
                    await repo.InsertQuoteAsync(normalized, ingestId, ct);
                    resolved.Add((normalized.Symbol, normalized));
                }
            }
        }

        if (resolved.Count == 0)
        {
            return Array.Empty<QuoteDto>();
        }

        var priorKeys = resolved
            .Where(r => r.Latest != null)
            .Select(r => (r.Sym, r.Latest!.TsUtc)).ToList();
        var priors = await repo.GetPriorQuotesBeforeAsync(priorKeys, ct);

        return resolved.Select(r =>
        {
            priors.TryGetValue(r.Sym, out var prior);
            var op = ovMap.TryGetValue(r.Sym, out var p) ? p : (decimal?)null;
            return QuoteDtoMapper.Map(r.Sym, r.Latest, prior, op);
        }).ToList();
    }

    private static string NormalizeSymbol(string symbol) =>
        (symbol ?? string.Empty).Trim().ToUpperInvariant();
}
