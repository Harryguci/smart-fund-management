using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

public sealed record MarketQuoteDto(
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("lastPrice")] decimal LastPrice,
    [property: JsonPropertyName("tsUtc")] DateTimeOffset TsUtc);

public sealed record PortfolioValuationPositionDto(
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("value")] decimal Value,
    [property: JsonPropertyName("tsUtc")] DateTimeOffset TsUtc,
    [property: JsonPropertyName("ageSeconds")] long AgeSeconds,
    [property: JsonPropertyName("isStale")] bool IsStale);

public sealed record PortfolioValuationPreviewResponse(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("asOf")] DateTimeOffset AsOf,
    [property: JsonPropertyName("maxQuoteAgeSeconds")] int MaxQuoteAgeSeconds,
    [property: JsonPropertyName("positions")] IReadOnlyList<PortfolioValuationPositionDto> Positions,
    [property: JsonPropertyName("totalValue")] decimal TotalValue,
    [property: JsonPropertyName("usedStaleQuotes")] bool UsedStaleQuotes);

