using System.Threading;
using System.Threading.Tasks;
using MarketDataService.Api.Providers;
using Xunit;

namespace MarketDataService.Tests;

public sealed class MockQuoteProviderTests
{
    [Fact]
    public async Task GetQuotesAsync_returns_quotes_for_symbols()
    {
        var provider = new MockQuoteProvider();
        var quotes = await provider.GetQuotesAsync(new[] { "AAPL", "MSFT" }, CancellationToken.None);

        Assert.NotNull(quotes);
        Assert.True(quotes.Count >= 2);
        Assert.All(quotes, q => Assert.True(q.LastPrice > 0m));
    }
}

