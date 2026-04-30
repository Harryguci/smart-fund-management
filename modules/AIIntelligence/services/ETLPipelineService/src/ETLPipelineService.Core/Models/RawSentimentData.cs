namespace ETLPipelineService.Core.Models;

public record RawSentimentData
{
    public string Ticker { get; init; } = string.Empty;
    public string Sentiment { get; init; } = string.Empty;
    public float Confidence { get; init; }
    public float BullishScore { get; init; }
    public float BearishScore { get; init; }
    public float NeutralScore { get; init; }
    public string? ArticleUrl { get; init; }
    public DateTime PublishedAt { get; init; }
}
