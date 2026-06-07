using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using MarketDataService.Api.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace MarketDataService.Tests;

public class QuoteEnrichmentServiceTests
{
    private static NormalizedQuote ValidQuote(string symbol, decimal price, string provider = "test", string currency = "USD") => new()
    {
        Symbol = symbol,
        Currency = currency,
        LastPrice = price,
        TsUtc = DateTimeOffset.UtcNow,
        ProviderTsUtc = DateTimeOffset.UtcNow,
        Provider = provider
    };

    [Fact]
    public async Task BuildEnrichedQuotesAsync_RedisHit_DoesNotCallProvider()
    {
        var quote = ValidQuote("AAPL", 150m);
        var cache = new FakeQuoteCache { Quotes = { ["AAPL"] = quote } };
        var repo = new FakeQuoteRepository();
        var provider = new TrackingQuoteProvider();
        var service = CreateService(allowFallback: false);

        var result = await service.BuildEnrichedQuotesAsync(
            ["AAPL"],
            cache,
            repo,
            new FakePriceOverrideRepository(),
            provider,
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(150m, result[0].LastPrice);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task BuildEnrichedQuotesAsync_DbHitWhenRedisMiss_DoesNotCallProvider()
    {
        var quote = ValidQuote("MSFT", 420m);
        var cache = new FakeQuoteCache();
        var repo = new FakeQuoteRepository { Latest = { ["MSFT"] = quote } };
        var provider = new TrackingQuoteProvider();
        var service = CreateService(allowFallback: false);

        var result = await service.BuildEnrichedQuotesAsync(
            ["MSFT"],
            cache,
            repo,
            new FakePriceOverrideRepository(),
            provider,
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(420m, result[0].LastPrice);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task BuildEnrichedQuotesAsync_NoCacheOrDb_FallbackDisabled_DoesNotCallProvider()
    {
        var cache = new FakeQuoteCache();
        var repo = new FakeQuoteRepository();
        var provider = new TrackingQuoteProvider();
        var service = CreateService(allowFallback: false);

        var result = await service.BuildEnrichedQuotesAsync(
            ["ZZZ"],
            cache,
            repo,
            new FakePriceOverrideRepository(),
            provider,
            CancellationToken.None);

        Assert.Empty(result);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task BuildEnrichedQuotesAsync_StaleDbQuote_FallbackDisabled_ReturnsDbWithoutProvider()
    {
        var stale = new NormalizedQuote
        {
            Symbol = "STALE",
            Currency = "USD",
            LastPrice = 0m,
            TsUtc = DateTimeOffset.UtcNow.AddHours(-1),
            Provider = "test"
        };
        var cache = new FakeQuoteCache();
        var repo = new FakeQuoteRepository { Latest = { ["STALE"] = stale } };
        var provider = new TrackingQuoteProvider();
        var service = CreateService(allowFallback: false);

        var result = await service.BuildEnrichedQuotesAsync(
            ["STALE"],
            cache,
            repo,
            new FakePriceOverrideRepository(),
            provider,
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(0m, result[0].LastPrice);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task BuildEnrichedQuotesAsync_NoData_FallbackEnabled_CallsProvider()
    {
        var cache = new FakeQuoteCache();
        var repo = new FakeQuoteRepository();
        var provider = new TrackingQuoteProvider
        {
            QuotesToReturn = [new ProviderQuote("NEW", 99m, DateTimeOffset.UtcNow)]
        };
        var service = CreateService(allowFallback: true);

        var result = await service.BuildEnrichedQuotesAsync(
            ["NEW"],
            cache,
            repo,
            new FakePriceOverrideRepository(),
            provider,
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(99m, result[0].LastPrice);
        Assert.Equal(1, provider.CallCount);
        Assert.True(cache.Stored.ContainsKey("NEW"));
        Assert.True(repo.Inserted.Count > 0);
    }

    [Fact]
    public async Task BuildEnrichedQuotesAsync_RestJsonProvider_NormalizesLegacyCurrencyToVnd()
    {
        var cache = new FakeQuoteCache();
        var repo = new FakeQuoteRepository();
        var provider = new TrackingQuoteProvider
        {
            ProviderName = "rest-json",
            QuotesToReturn = [new ProviderQuote("FPT", 74800m, DateTimeOffset.UtcNow, Currency: "USD")]
        };
        var service = CreateService(allowFallback: true);

        var result = await service.BuildEnrichedQuotesAsync(
            ["FPT"],
            cache,
            repo,
            new FakePriceOverrideRepository(),
            provider,
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal("VND", result[0].Currency);
        Assert.Single(repo.Inserted);
        Assert.Equal("VND", repo.Inserted[0].Currency);
    }

    private static QuoteEnrichmentService CreateService(bool allowFallback) =>
        new(Options.Create(new MarketDataOptions { AllowProviderFallbackOnRead = allowFallback }));

    private sealed class FakeQuoteCache : IQuoteCache
    {
        public Dictionary<string, NormalizedQuote> Quotes { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, NormalizedQuote> Stored { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Task<NormalizedQuote?> GetLatestAsync(string symbol, CancellationToken ct) =>
            Task.FromResult(Quotes.TryGetValue(symbol, out var q) ? q : null);

        public Task SetLatestAsync(NormalizedQuote quote, CancellationToken ct)
        {
            Stored[quote.Symbol] = quote;
            Quotes[quote.Symbol] = quote;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeQuoteRepository : IQuoteRepository
    {
        public Dictionary<string, NormalizedQuote?> Latest { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<NormalizedQuote> Inserted { get; } = [];

        public Task InsertQuoteAsync(NormalizedQuote quote, Guid ingestId, CancellationToken ct)
        {
            Inserted.Add(quote);
            Latest[quote.Symbol] = quote;
            return Task.CompletedTask;
        }

        public Task<NormalizedQuote?> GetLatestQuoteAsync(string symbol, CancellationToken ct) =>
            Task.FromResult(Latest.TryGetValue(symbol, out var q) ? q : null);

        public Task<IReadOnlyList<NormalizedQuote>> GetQuoteHistoryAsync(
            string symbol,
            DateTimeOffset? fromUtc,
            DateTimeOffset? toUtc,
            int limit,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<NormalizedQuote>>(Array.Empty<NormalizedQuote>());

        public Task<IReadOnlyDictionary<string, NormalizedQuote?>> GetPriorQuotesBeforeAsync(
            IReadOnlyList<(string Symbol, DateTimeOffset BeforeUtc)> keys,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<string, NormalizedQuote?>>(
                new Dictionary<string, NormalizedQuote?>(StringComparer.OrdinalIgnoreCase));
    }

    private sealed class FakePriceOverrideRepository : IPriceOverrideRepository
    {
        public Task<IReadOnlyDictionary<string, decimal>> GetOverridePricesForSymbolsAsync(
            IReadOnlyList<string> symbols,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<string, decimal>>(
                new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase));

        public Task<PriceOverrideRow?> GetRowAsync(string symbol, CancellationToken ct) =>
            Task.FromResult<PriceOverrideRow?>(null);

        public Task UpsertAsync(
            string symbol,
            decimal overridePrice,
            string? reason,
            string? createdBySub,
            CancellationToken ct) => Task.CompletedTask;

        public Task DeleteAsync(string symbol, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class TrackingQuoteProvider : IStockQuoteProvider
    {
        public string ProviderName { get; init; } = "tracking";
        public int CallCount { get; private set; }
        public IReadOnlyList<ProviderQuote> QuotesToReturn { get; init; } = Array.Empty<ProviderQuote>();

        public Task<IReadOnlyList<ProviderQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
        {
            CallCount++;
            return Task.FromResult(QuotesToReturn);
        }
    }
}
