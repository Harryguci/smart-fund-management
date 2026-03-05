using System.Collections.Concurrent;

namespace MarketDataService.Api.Providers;

internal sealed class MockQuoteProvider : IStockQuoteProvider
{
    private readonly ConcurrentDictionary<string, decimal> _prices = new(StringComparer.OrdinalIgnoreCase);
    private readonly Random _rng = new();

    public string ProviderName => "mock";

    public Task<IReadOnlyList<ProviderQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var results = new List<ProviderQuote>(symbols.Count);

        foreach (var raw in symbols)
        {
            var symbol = (raw ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(symbol)) continue;

            var basePrice = _prices.GetOrAdd(symbol, _ => 50m + (decimal)_rng.NextDouble() * 200m);
            var delta = ((decimal)_rng.NextDouble() - 0.5m) * Math.Max(0.01m, basePrice * 0.002m);
            var next = Math.Max(0.01m, basePrice + delta);
            _prices[symbol] = next;

            results.Add(new ProviderQuote(
                Symbol: symbol,
                LastPrice: decimal.Round(next, 4),
                ProviderTsUtc: now,
                Bid: decimal.Round(next - 0.01m, 4),
                Ask: decimal.Round(next + 0.01m, 4),
                Volume: _rng.Next(10_000, 5_000_000),
                Currency: "USD",
                Sequence: null));
        }

        return Task.FromResult<IReadOnlyList<ProviderQuote>>(results);
    }
}

