using MarketDataService.Api.Infrastructure;
using Xunit;

namespace MarketDataService.Tests;

public class QuoteDtoMapperTests
{
    private static NormalizedQuote Q(string symbol, decimal price, DateTimeOffset ts) => new()
    {
        Symbol = symbol,
        Currency = "USD",
        LastPrice = price,
        TsUtc = ts,
        Provider = "test"
    };

    [Fact]
    public void Map_WithPrior_ComputesChangeAndPercent()
    {
        var t2 = DateTimeOffset.UtcNow;
        var t1 = t2.AddMinutes(-5);
        var latest = Q("AAPL", 110m, t2);
        var prior = Q("AAPL", 100m, t1);

        var dto = QuoteDtoMapper.Map("AAPL", latest, prior, overridePrice: null);

        Assert.Equal(110m, dto.LastPrice);
        Assert.Equal(100m, dto.PreviousLastPrice);
        Assert.Equal(10m, dto.Change);
        Assert.Equal(10m, dto.ChangePercent);
        Assert.False(dto.IsPriceOverridden);
    }

    [Fact]
    public void Map_WithOverride_UsesOverrideForLastAndChange()
    {
        var t2 = DateTimeOffset.UtcNow;
        var t1 = t2.AddMinutes(-5);
        var latest = Q("BTC", 100m, t2);
        var prior = Q("BTC", 100m, t1);

        var dto = QuoteDtoMapper.Map("BTC", latest, prior, 102m);

        Assert.Equal(102m, dto.LastPrice);
        Assert.Equal(2m, dto.Change);
        Assert.Equal(2m, dto.ChangePercent);
        Assert.True(dto.IsPriceOverridden);
    }

    [Fact]
    public void Map_NoPrior_LeavesChangeNull()
    {
        var latest = Q("X", 50m, DateTimeOffset.UtcNow);
        var dto = QuoteDtoMapper.Map("X", latest, prior: null, overridePrice: null);

        Assert.Null(dto.PreviousLastPrice);
        Assert.Null(dto.Change);
        Assert.Null(dto.ChangePercent);
    }

    [Fact]
    public void Map_PriorZero_LeavesPercentNull()
    {
        var t2 = DateTimeOffset.UtcNow;
        var t1 = t2.AddMinutes(-1);
        var latest = Q("Z", 1m, t2);
        var prior = Q("Z", 0m, t1);

        var dto = QuoteDtoMapper.Map("Z", latest, prior, null);

        Assert.NotNull(dto.Change);
        Assert.Null(dto.ChangePercent);
    }
}
