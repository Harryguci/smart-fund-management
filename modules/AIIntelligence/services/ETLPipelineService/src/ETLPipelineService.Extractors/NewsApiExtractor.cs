using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Extractors;

/// <summary>
/// Extracts news articles from NewsCrawlerService via keyset pagination on /api/v1/articles/changes.
/// </summary>
public class NewsApiExtractor : IExtractor<RawArticle>
{
    public const string ProviderName = "api";

    private const string PipelineName = "news-data";
    private const string WatermarkType = "article_cursor";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly string _apiBaseUrl;
    private readonly HttpClient _httpClient;
    private readonly IPipelineCheckpointStore _checkpointStore;
    private readonly NewsCrawlerOptions _options;
    private readonly ILogger<NewsApiExtractor> _logger;

    public NewsApiExtractor(
        string apiBaseUrl,
        HttpClient httpClient,
        IPipelineCheckpointStore checkpointStore,
        NewsCrawlerOptions options,
        ILogger<NewsApiExtractor> logger)
    {
        _apiBaseUrl = apiBaseUrl.TrimEnd('/');
        _httpClient = httpClient;
        _checkpointStore = checkpointStore;
        _options = options;
        _logger = logger;
    }

    public async IAsyncEnumerable<RawArticle> ExtractAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var pageSize = Math.Clamp(_options.PageSize, 1, 200);

        _logger.LogInformation(
            "Starting keyset extraction from NewsCrawler API at {BaseUrl} (pageSize={PageSize})",
            _apiBaseUrl,
            pageSize);

        var cursor = await _checkpointStore.GetWatermarkAsync(
            PipelineName,
            ProviderName,
            watermarkType: WatermarkType,
            ct: ct);
        var (cursorAt, cursorId) = ParseCursor(cursor);

        _logger.LogInformation(
            "Extracting news articles after cursor crawledAt={CursorAt} articleId={CursorId}",
            cursorAt,
            cursorId);

        var yielded = 0;
        var pagesFetched = 0;

        while (!ct.IsCancellationRequested)
        {
            if (_options.MaxPagesPerRun > 0 && pagesFetched >= _options.MaxPagesPerRun)
            {
                _logger.LogWarning(
                    "Reached MaxPagesPerRun={MaxPages}; stopping extraction with partial batch",
                    _options.MaxPagesPerRun);
                break;
            }

            var page = await FetchChangesPageAsync(cursorAt, cursorId, pageSize, ct);
            pagesFetched++;

            if (page.Items.Count == 0)
            {
                break;
            }

            foreach (var dto in page.Items)
            {
                yielded++;
                yield return dto.ToRawArticle();
            }

            if (!page.HasMore)
            {
                break;
            }

            var last = page.Items[^1];
            cursorAt = last.CrawledAt;
            cursorId = last.Id;
        }

        _logger.LogInformation(
            "Extraction completed — yielded {Count} articles across {Pages} page(s)",
            yielded,
            pagesFetched);
    }

    private async Task<ArticleChangesPage> FetchChangesPageAsync(
        DateTime? afterCrawledAt,
        Guid afterId,
        int limit,
        CancellationToken ct)
    {
        var query = new List<string> { $"limit={limit}" };
        if (afterCrawledAt is not null)
        {
            query.Add(
                $"after_crawled_at={Uri.EscapeDataString(afterCrawledAt.Value.ToUniversalTime().ToString("O"))}");
            if (afterId != Guid.Empty)
            {
                query.Add($"after_id={afterId:D}");
            }
        }

        var url = $"{_apiBaseUrl}/api/v1/articles/changes?{string.Join("&", query)}";
        using var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var page = await response.Content.ReadFromJsonAsync<ArticleChangesPage>(JsonOptions, ct);
        return page ?? new ArticleChangesPage();
    }

    private static (DateTime? CrawledAt, Guid ArticleId) ParseCursor(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return (null, Guid.Empty);
        }

        var parts = cursor.Split('|', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return (null, Guid.Empty);
        }

        if (!DateTime.TryParse(parts[0], null, System.Globalization.DateTimeStyles.RoundtripKind, out var crawledAt))
        {
            return (null, Guid.Empty);
        }

        if (!Guid.TryParse(parts[1], out var articleId))
        {
            return (null, Guid.Empty);
        }

        return (crawledAt, articleId);
    }

    private sealed class ArticleChangesPage
    {
        public int Limit { get; init; }
        public bool HasMore { get; init; }
        public List<RawArticleDto> Items { get; init; } = [];
    }

    private sealed class RawArticleDto
    {
        public Guid Id { get; init; }
        public string Url { get; init; } = string.Empty;
        public string Source { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string? Summary { get; init; }
        public string? Content { get; init; }
        public string? Author { get; init; }
        public string[]? Tickers { get; init; }
        public DateTime? PublishedAt { get; init; }
        public DateTime CrawledAt { get; init; }

        [JsonPropertyName("metadata_")]
        public JsonElement? Metadata { get; init; }

        public RawArticle ToRawArticle() => new()
        {
            Id = Id,
            Url = Url,
            Source = Source,
            Title = Title,
            Summary = Summary,
            Content = Content,
            Author = Author,
            Tickers = Tickers,
            MetadataJson = Metadata?.GetRawText(),
            PublishedAt = PublishedAt,
            CrawledAt = CrawledAt
        };
    }
}
