using MarketDataService.Api.Contracts;

namespace MarketDataService.Api.Infrastructure;

internal static class QuoteDtoMapper
{
    public static QuoteDto Map(
        NormalizedQuote latest,
        NormalizedQuote? prior,
        decimal? overridePrice)
    {
        var lastPrice = overridePrice ?? latest.LastPrice;
        var prev = prior?.LastPrice;
        decimal? change = prev.HasValue ? lastPrice - prev.Value : null;
        decimal? changePercent = prev is > 0 ? (change!.Value / prev.Value) * 100m : null;

        return new QuoteDto
        {
            Symbol = latest.Symbol,
            Currency = latest.Currency,
            LastPrice = lastPrice,
            Bid = latest.Bid,
            Ask = latest.Ask,
            Volume = latest.Volume,
            TsUtc = latest.TsUtc,
            ProviderTsUtc = latest.ProviderTsUtc,
            Provider = latest.Provider,
            Sequence = latest.Sequence,
            PreviousLastPrice = prev,
            Change = change,
            ChangePercent = changePercent,
            IsPriceOverridden = overridePrice.HasValue
        };
    }
}
