using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Services;
using Xunit;

namespace MarketDataService.Tests;

public sealed class EodHistoricalSyncServiceTests
{
    [Fact]
    public void ResolvePairs_uses_EodData_Symbols_when_present()
    {
        var eod = new EodDataOptions
        {
            DefaultExchange = "NYSE",
            MaxSymbolsPerSync = 10,
            Symbols =
            [
                new EodSymbolEntry { Exchange = "", Symbol = "spy" },
                new EodSymbolEntry { Exchange = "AMEX", Symbol = "GLD" }
            ]
        };

        var pairs = EodHistoricalSyncService.ResolvePairs(eod, ["IGNORE"]);
        Assert.Equal(2, pairs.Count);
        Assert.Contains(("NYSE", "SPY"), pairs);
        Assert.Contains(("AMEX", "GLD"), pairs);
    }

    [Fact]
    public void ResolvePairs_falls_back_to_MarketData_symbols()
    {
        var eod = new EodDataOptions
        {
            DefaultExchange = "NASDAQ",
            MaxSymbolsPerSync = 10,
            Symbols = []
        };

        var pairs = EodHistoricalSyncService.ResolvePairs(eod, ["aapl", "MSFT"]);
        Assert.Equal(2, pairs.Count);
        Assert.Contains(("NASDAQ", "AAPL"), pairs);
        Assert.Contains(("NASDAQ", "MSFT"), pairs);
    }

    [Fact]
    public void ResolvePairs_respects_MaxSymbolsPerSync_and_dedupes()
    {
        var eod = new EodDataOptions
        {
            DefaultExchange = "NASDAQ",
            MaxSymbolsPerSync = 2,
            Symbols =
            [
                new EodSymbolEntry { Symbol = "AAPL" },
                new EodSymbolEntry { Symbol = "aapl" },
                new EodSymbolEntry { Symbol = "MSFT" },
                new EodSymbolEntry { Symbol = "TSLA" }
            ]
        };

        var pairs = EodHistoricalSyncService.ResolvePairs(eod, null);
        Assert.Equal(2, pairs.Count);
    }
}
