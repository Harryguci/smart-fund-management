namespace ETLPipelineService.Core.Models;

public record RawArticle
{
    public Guid Id { get; init; }
    public string Url { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Summary { get; init; }
    public string? Content { get; init; }
    public string? Author { get; init; }
    public string[]? Tickers { get; init; }
    public string? MetadataJson { get; init; }
    public DateTime? PublishedAt { get; init; }
    public DateTime CrawledAt { get; init; }
}
