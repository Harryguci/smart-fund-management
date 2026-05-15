using System.Collections.Concurrent;
using MarketDataService.Api.Infrastructure;

namespace MarketDataService.Api.Providers;

/// <summary>
/// Routes symbols to registered sub-providers by symbol-to-provider mapping from DB.
/// Fetches quotes from each provider in parallel and merges results.
/// </summary>
internal sealed class CompositeQuoteProvider : IStockQuoteProvider
{
    public string ProviderName => "composite";

    private static readonly TimeSpan ProviderFetchTimeout = TimeSpan.FromSeconds(5);

    private readonly ISymbolRepository _symbolRepo;
    private readonly RestJsonQuoteProvider? _restJsonProvider;
    private readonly AlphaVantageQuoteProvider? _alphaVantageProvider;
    private readonly MassiveQuoteProvider? _massiveProvider;
    private readonly MockQuoteProvider? _mockProvider;
    private readonly ILogger<CompositeQuoteProvider> _logger;

    // Provider name constants matching config
    private const string ProviderRestJson = "rest-json";
    private const string ProviderAlphaVantage = "alphavantage";
    private const string ProviderMassive = "massive";
    private const string ProviderMock = "mock";

    public CompositeQuoteProvider(
        ISymbolRepository symbolRepo,
        ILogger<CompositeQuoteProvider> logger,
        RestJsonQuoteProvider? restJsonProvider = null,
        AlphaVantageQuoteProvider? alphaVantageProvider = null,
        MassiveQuoteProvider? massiveProvider = null,
        MockQuoteProvider? mockProvider = null)
    {
        _symbolRepo = symbolRepo;
        _logger = logger;
        _restJsonProvider = restJsonProvider;
        _alphaVantageProvider = alphaVantageProvider;
        _massiveProvider = massiveProvider;
        _mockProvider = mockProvider;
    }

    public async Task<IReadOnlyList<ProviderQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        if (symbols.Count == 0)
            return Array.Empty<ProviderQuote>();

        var symbolToProviders = await ResolveProviderAssignmentsAsync(symbols, ct);
        var remaining = new HashSet<string>(symbols.Select(NormalizeSymbol), StringComparer.OrdinalIgnoreCase);
        var merged = new Dictionary<string, ProviderQuote>(StringComparer.OrdinalIgnoreCase);

        var maxRounds = symbolToProviders.Values.DefaultIfEmpty(Array.Empty<string>()).Max(static list => list.Count);
        for (var round = 0; round < maxRounds && remaining.Count > 0; round++)
        {
            var providerGroups = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var symbol in remaining.ToList())
            {
                if (!symbolToProviders.TryGetValue(symbol, out var providers) || round >= providers.Count)
                {
                    continue;
                }

                var providerName = providers[round];
                if (!providerGroups.TryGetValue(providerName, out var list))
                {
                    list = new List<string>();
                    providerGroups[providerName] = list;
                }

                list.Add(symbol);
            }

            if (providerGroups.Count == 0)
            {
                break;
            }

            var tasks = new List<Task<(string ProviderName, IReadOnlyList<ProviderQuote> Quotes)>>(providerGroups.Count);

            foreach (var kvp in providerGroups)
            {
                var providerName = kvp.Key;
                var providerSymbols = kvp.Value;

                _logger.LogInformation("Routing {Count} symbols to provider '{Provider}' on round {Round}: {Symbols}",
                    providerSymbols.Count, providerName, round + 1, string.Join(", ", providerSymbols));

                var provider = ResolveProvider(providerName);
                if (provider == null)
                {
                    _logger.LogWarning("No provider implementation registered for provider name '{Provider}'", providerName);
                    continue;
                }

                tasks.Add(FetchProviderQuotesAsync(providerName, provider, providerSymbols, ct));
            }

            if (tasks.Count == 0)
            {
                continue;
            }

            var results = await Task.WhenAll(tasks);

            foreach (var (_, quotes) in results)
            {
                foreach (var quote in quotes)
                {
                    var normalized = NormalizeSymbol(quote.Symbol);
                    if (quote.LastPrice <= 0)
                    {
                        _logger.LogWarning(
                            "Ignoring non-positive quote for {Symbol} while resolving provider fallback.",
                            normalized);
                        continue;
                    }

                    merged[normalized] = quote with { Symbol = normalized };
                    remaining.Remove(normalized);
                }
            }
        }

        if (merged.Count == 0)
        {
            _logger.LogWarning("No quotes returned after trying all providers for symbols: {Symbols}", string.Join(", ", symbols));
        }
        else
        {
            _logger.LogInformation("Composite provider returned {Count} quotes after provider fallback", merged.Count);
        }

        return merged.Values.ToList();
    }

    /// <summary>
    /// Resolves provider name for each symbol from DB. Falls back to config-based defaults.
    /// </summary>
    private async Task<Dictionary<string, IReadOnlyList<string>>> ResolveProviderAssignmentsAsync(
        IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);

        // Get all active symbol configs from DB (includes provider_name)
        var activeSymbols = await _symbolRepo.GetActiveSymbolsAsync(ct);
        var activeSymbolMap = activeSymbols
            .Where(s => !string.IsNullOrWhiteSpace(s.ProviderName))
            .ToDictionary(s => s.Symbol, s => s.ProviderName, StringComparer.OrdinalIgnoreCase);

        // For each requested symbol, resolve its provider
        foreach (var symbol in symbols)
        {
            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) continue;

            // Priority 1: DB has explicit provider mapping
            if (activeSymbolMap.TryGetValue(normalized, out var dbProvider) && !string.IsNullOrWhiteSpace(dbProvider))
            {
                result[normalized] = MarketSymbolRouting.ResolveProviderCandidates(normalized, dbProvider);
                continue;
            }

            // Priority 2: Infer provider family from symbol and fall back across providers.
            result[normalized] = MarketSymbolRouting.ResolveProviderCandidates(normalized);
        }

        return result;
    }

    private async Task<(string ProviderName, IReadOnlyList<ProviderQuote> Quotes)> FetchProviderQuotesAsync(
        string providerName,
        IStockQuoteProvider provider,
        IReadOnlyList<string> symbols,
        CancellationToken ct)
    {
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(ProviderFetchTimeout);

            var quotes = await provider.GetQuotesAsync(symbols, timeoutCts.Token);
            return (providerName, quotes);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Provider '{Provider}' timed out after {TimeoutSeconds}s while fetching {Count} symbols.",
                providerName,
                ProviderFetchTimeout.TotalSeconds,
                symbols.Count);
            return (providerName, Array.Empty<ProviderQuote>());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Provider '{Provider}' failed while fetching {Count} symbols.", providerName, symbols.Count);
            return (providerName, Array.Empty<ProviderQuote>());
        }
    }

    private IStockQuoteProvider? ResolveProvider(string providerName)
    {
        return providerName.ToLowerInvariant() switch
        {
            ProviderRestJson => _restJsonProvider,
            ProviderAlphaVantage => _alphaVantageProvider,
            ProviderMassive => _massiveProvider,
            ProviderMock => _mockProvider,
            _ => null
        };
    }

    private static string NormalizeSymbol(string symbol) =>
        (symbol ?? string.Empty).Trim().ToUpperInvariant();
}
