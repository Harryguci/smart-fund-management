using Dapper;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Extractors;

public class NewsExtractor : IExtractor<RawArticle>
{
    private const string PipelineName = "news-data";
    private const string ProviderName = "db";
    private const string WatermarkType = "article_cursor";

    private readonly string _connectionString;
    private readonly IPipelineCheckpointStore _checkpointStore;
    private readonly ILogger<NewsExtractor> _logger;

    public NewsExtractor(
        string connectionString,
        IPipelineCheckpointStore checkpointStore,
        ILogger<NewsExtractor> logger)
    {
        _connectionString = connectionString;
        _checkpointStore = checkpointStore;
        _logger = logger;
    }

    public async IAsyncEnumerable<RawArticle> ExtractAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        _logger.LogInformation("Starting extraction from NewsCrawler database");

        var cursor = await _checkpointStore.GetWatermarkAsync(
            PipelineName,
            ProviderName,
            watermarkType: WatermarkType,
            ct: ct);
        var (lastCrawledAt, lastArticleId) = ParseCursor(cursor);

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = """
            SELECT 
                id as Id, 
                url as Url, 
                source as Source, 
                title as Title, 
                summary as Summary, 
                content as Content, 
                author as Author,
                tickers as Tickers, 
                metadata::text as MetadataJson,
                published_at as PublishedAt, 
                crawled_at as CrawledAt
            FROM crawled_articles
            WHERE (
                CAST(@lastCrawledAt AS timestamp with time zone) IS NULL
                OR crawled_at > CAST(@lastCrawledAt AS timestamp with time zone)
                OR (
                    crawled_at = CAST(@lastCrawledAt AS timestamp with time zone)
                    AND id > COALESCE(CAST(@lastArticleId AS uuid), '00000000-0000-0000-0000-000000000000'::uuid)
                )
            )
            ORDER BY crawled_at ASC, id ASC
            """;

        _logger.LogInformation(
            "Extracting news articles after cursor crawledAt={LastCrawledAt} articleId={LastArticleId}",
            lastCrawledAt,
            lastArticleId);

        using var reader = await connection.ExecuteReaderAsync(new CommandDefinition(
            sql,
            new
            {
                lastCrawledAt,
                lastArticleId = lastArticleId == Guid.Empty ? (Guid?)null : lastArticleId
            },
            cancellationToken: ct));
        var rowParser = reader.GetRowParser<RawArticle>();

        while (await reader.ReadAsync(ct))
        {
            yield return rowParser(reader);
        }

        _logger.LogInformation("Extraction completed");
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
}
