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

        // 1. Resolve provider assignments from DB
        var symbolToProvider = await ResolveProviderAssignmentsAsync(symbols, ct);

        // 2. Group by provider
        var providerGroups = GroupByProvider(symbolToProvider);

        if (providerGroups.Count == 0)
        {
            _logger.LogWarning("No symbols could be assigned to any provider. All symbols: {Symbols}", string.Join(", ", symbols));
            return Array.Empty<ProviderQuote>();
        }

        // 3. Fetch from each provider in parallel
        var tasks = new List<Task<IReadOnlyList<ProviderQuote>>>(providerGroups.Count);
        var providerNames = new List<string>(providerGroups.Count);

        foreach (var kvp in providerGroups)
        {
            var providerName = kvp.Key;
            var providerSymbols = kvp.Value;

            if (providerSymbols.Count == 0) continue;

            _logger.LogInformation("Routing {Count} symbols to provider '{Provider}': {Symbols}",
                providerSymbols.Count, providerName, string.Join(", ", providerSymbols));

            var provider = ResolveProvider(providerName);
            if (provider == null)
            {
                _logger.LogWarning("No provider implementation registered for provider name '{Provider}'", providerName);
                continue;
            }

            tasks.Add(provider.GetQuotesAsync(providerSymbols, ct));
            providerNames.Add(providerName);
        }

        if (tasks.Count == 0)
            return Array.Empty<ProviderQuote>();

        // Await all provider calls concurrently
        var results = await Task.WhenAll(tasks);

        // 4. Merge results, deduplicate by symbol (last wins)
        var merged = new Dictionary<string, ProviderQuote>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < results.Length; i++)
        {
            foreach (var quote in results[i])
            {
                merged[quote.Symbol] = quote;
            }
        }

        _logger.LogInformation("Composite provider returned {Count} quotes from {ProviderCount} providers",
            merged.Count, providerGroups.Count);

        return merged.Values.ToList();
    }

    /// <summary>
    /// Resolves provider name for each symbol from DB. Falls back to config-based defaults.
    /// </summary>
    private async Task<Dictionary<string, string>> ResolveProviderAssignmentsAsync(
        IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Get all active symbol configs from DB (includes provider_name)
        var activeSymbols = await _symbolRepo.GetActiveSymbolsAsync(ct);
        var activeSymbolMap = activeSymbols
            .Where(s => !string.IsNullOrWhiteSpace(s.ProviderName))
            .ToDictionary(s => s.Symbol, s => s.ProviderName, StringComparer.OrdinalIgnoreCase);

        // For each requested symbol, resolve its provider
        foreach (var symbol in symbols)
        {
            var normalized = symbol.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(normalized)) continue;

            // Priority 1: DB has explicit provider mapping
            if (activeSymbolMap.TryGetValue(normalized, out var dbProvider) && !string.IsNullOrWhiteSpace(dbProvider))
            {
                result[normalized] = dbProvider;
                continue;
            }

            // Priority 2: Default to rest-json (VnStockService)
            result[normalized] = ProviderRestJson;
        }

        return result;
    }

    private Dictionary<string, List<string>> GroupByProvider(Dictionary<string, string> symbolToProvider)
    {
        var groups = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var kvp in symbolToProvider)
        {
            if (!groups.TryGetValue(kvp.Value, out var list))
            {
                list = new List<string>();
                groups[kvp.Value] = list;
            }
            list.Add(kvp.Key);
        }
        return groups;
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
}
