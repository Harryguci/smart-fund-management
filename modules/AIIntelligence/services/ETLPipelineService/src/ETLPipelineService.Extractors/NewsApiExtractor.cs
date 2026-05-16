using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Extractors;

/// <summary>
/// Extracts news articles from a remote NewsCrawlerService HTTP API (when the crawler DB is not reachable).
/// </summary>
public class NewsApiExtractor : IExtractor<RawArticle>
{
    public const string ProviderName = "api";

    private const string PipelineName = "news-data";
    private const string WatermarkType = "article_cursor";
    private const int PageSize = 200;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly string _apiBaseUrl;
    private readonly HttpClient _httpClient;
    private readonly IPipelineCheckpointStore _checkpointStore;
    private readonly ILogger<NewsApiExtractor> _logger;

    public NewsApiExtractor(
        string apiBaseUrl,
        HttpClient httpClient,
        IPipelineCheckpointStore checkpointStore,
        ILogger<NewsApiExtractor> logger)
    {
        _apiBaseUrl = apiBaseUrl.TrimEnd('/');
        _httpClient = httpClient;
        _checkpointStore = checkpointStore;
        _logger = logger;
    }

    public async IAsyncEnumerable<RawArticle> ExtractAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Starting extraction from NewsCrawler API at {BaseUrl}",
            _apiBaseUrl);

        var cursor = await _checkpointStore.GetWatermarkAsync(
            PipelineName,
            ProviderName,
            watermarkType: WatermarkType,
            ct: ct);
        var (lastCrawledAt, lastArticleId) = ParseCursor(cursor);

        _logger.LogInformation(
            "Extracting news articles after cursor crawledAt={LastCrawledAt} articleId={LastArticleId}",
            lastCrawledAt,
            lastArticleId);

        var offset = 0;
        var yielded = 0;

        while (!ct.IsCancellationRequested)
        {
            var page = await FetchPageAsync(offset, ct);
            if (page.Items.Count == 0)
            {
                break;
            }

            foreach (var dto in page.Items.OrderBy(a => a.CrawledAt).ThenBy(a => a.Id))
            {
                var item = dto.ToRawArticle();
                if (!IsAfterCursor(item, lastCrawledAt, lastArticleId))
                {
                    continue;
                }

                yielded++;
                yield return item;
            }

            offset += page.Items.Count;
            if (offset >= page.Total)
            {
                break;
            }
        }

        _logger.LogInformation("Extraction completed — yielded {Count} articles", yielded);
    }

    private async Task<ArticleListPage> FetchPageAsync(int offset, CancellationToken ct)
    {
        var url = $"{_apiBaseUrl}/api/v1/articles?limit={PageSize}&offset={offset}";
        using var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var page = await response.Content.ReadFromJsonAsync<ArticleListPage>(JsonOptions, ct);
        return page ?? new ArticleListPage();
    }

    private static bool IsAfterCursor(RawArticle article, DateTime? lastCrawledAt, Guid lastArticleId)
    {
        if (lastCrawledAt is null)
        {
            return true;
        }

        if (article.CrawledAt > lastCrawledAt.Value)
        {
            return true;
        }

        return article.CrawledAt == lastCrawledAt.Value && article.Id.CompareTo(lastArticleId) > 0;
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

    private sealed class ArticleListPage
    {
        public int Total { get; init; }
        public int Limit { get; init; }
        public int Offset { get; init; }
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
