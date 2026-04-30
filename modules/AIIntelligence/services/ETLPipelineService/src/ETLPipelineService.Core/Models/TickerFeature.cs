namespace ETLPipelineService.Core.Models;

public record TickerFeatureKey(string Ticker, DateOnly Date);

public record TickerFeature
{
    public TickerFeatureKey Key { get; init; } = default!;
    public decimal? Rsi14 { get; init; }
    public decimal? Macd { get; init; }
    public decimal? MacdSignal { get; init; }
    public decimal? MacdHist { get; init; }
    public decimal? SentimentScore { get; init; }
    public int? SentimentCount { get; init; }
    public float[]? Embedding { get; init; }
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}
