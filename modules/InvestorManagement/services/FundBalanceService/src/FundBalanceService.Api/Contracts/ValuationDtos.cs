using System.Text.Json.Serialization;

namespace FundBalanceService.Api.Contracts;

public sealed record ValuationPositionRequest
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; init; }
}

public sealed record ValuationPreviewRequest
{
    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "USD";

    [JsonPropertyName("positions")]
    public List<ValuationPositionRequest> Positions { get; init; } = new();
}

public sealed record ValuationPositionResultDto
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; init; } = default!;

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; init; }

    [JsonPropertyName("price")]
    public decimal Price { get; init; }

    [JsonPropertyName("value")]
    public decimal Value { get; init; }

    [JsonPropertyName("tsUtc")]
    public DateTimeOffset TsUtc { get; init; }

    [JsonPropertyName("ageSeconds")]
    public long AgeSeconds { get; init; }

    [JsonPropertyName("isStale")]
    public bool IsStale { get; init; }
}

public sealed record ValuationPreviewResponseDto
{
    [JsonPropertyName("fundId")]
    public string FundId { get; init; } = default!;

    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "USD";

    [JsonPropertyName("asOf")]
    public DateTimeOffset AsOf { get; init; }

    [JsonPropertyName("maxQuoteAgeSeconds")]
    public int MaxQuoteAgeSeconds { get; init; }

    [JsonPropertyName("positions")]
    public List<ValuationPositionResultDto> Positions { get; init; } = new();

    [JsonPropertyName("totalValue")]
    public decimal TotalValue { get; init; }

    [JsonPropertyName("usedStaleQuotes")]
    public bool UsedStaleQuotes { get; init; }
}

