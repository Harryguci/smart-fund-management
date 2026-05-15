using MarketDataService.Api.Contracts;

namespace MarketDataService.Api.Infrastructure;

internal static class QuoteDtoMapper
{
    public static QuoteDto Map(
        string symbol,
        NormalizedQuote? latest,
        NormalizedQuote? prior,
        decimal? overridePrice)
    {
        var lastPrice = overridePrice ?? latest?.LastPrice ?? 0;
        var prev = prior?.LastPrice;
        decimal? change = prev.HasValue ? lastPrice - prev.Value : null;
        decimal? changePercent = prev is > 0 ? (change!.Value / prev.Value) * 100m : null;

        return new QuoteDto
        {
            Symbol = symbol,
            Currency = latest?.Currency ?? "VND",
            LastPrice = lastPrice,
            Bid = latest?.Bid,
            Ask = latest?.Ask,
            Volume = latest?.Volume,
            TsUtc = latest?.TsUtc ?? DateTimeOffset.UtcNow,
            ProviderTsUtc = latest?.ProviderTsUtc ?? latest?.TsUtc,
            Provider = latest?.Provider ?? "Manual",
            Sequence = latest?.Sequence,
            PreviousLastPrice = prev,
            Change = change,
            ChangePercent = changePercent,
            IsPriceOverridden = overridePrice.HasValue
        };
    }
}
