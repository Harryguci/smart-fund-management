using System.Text.Json;
using Dapper;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Loaders;

/// <summary>
/// Persists raw news articles into the SmartFund_ETL feature store so downstream AI services
/// read ETL output only (not the NewsCrawler operational database).
/// </summary>
public class EtlNewsArticleLoader : ILoader<RawArticle>
{
    private const int MaxRetries = 3;

    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<EtlNewsArticleLoader> _logger;

    public EtlNewsArticleLoader(NpgsqlDataSource dataSource, ILogger<EtlNewsArticleLoader> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    public EtlNewsArticleLoader(string connectionString, ILogger<EtlNewsArticleLoader> logger)
        : this(NpgsqlDataSource.Create(connectionString), logger)
    {
    }

    public async Task LoadAsync(RawArticle data, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO etl_news_articles (
                id,
                url,
                source,
                title,
                summary,
                content,
                author,
                tickers,
                tags,
                metadata,
                published_at,
                crawled_at
            ) VALUES (
                @Id,
                @Url,
                @Source,
                @Title,
                @Summary,
                @Content,
                @Author,
                @Tickers,
                @Tags,
                CAST(@MetadataJson AS jsonb),
                @PublishedAt,
                @CrawledAt
            )
            ON CONFLICT (id) DO UPDATE SET
                url = EXCLUDED.url,
                source = EXCLUDED.source,
                title = EXCLUDED.title,
                summary = EXCLUDED.summary,
                content = EXCLUDED.content,
                author = EXCLUDED.author,
                tickers = EXCLUDED.tickers,
                tags = EXCLUDED.tags,
                metadata = EXCLUDED.metadata,
                published_at = EXCLUDED.published_at,
                crawled_at = EXCLUDED.crawled_at,
                ingested_at = CURRENT_TIMESTAMP
            """;

        var metadata = NormalizeMetadataJson(data.MetadataJson);

        var parameters = new
        {
            data.Id,
            data.Url,
            Source = data.Source ?? string.Empty,
            data.Title,
            data.Summary,
            data.Content,
            data.Author,
            Tickers = data.Tickers ?? Array.Empty<string>(),
            Tags = Array.Empty<string>(),
            MetadataJson = metadata,
            PublishedAt = data.PublishedAt,
            data.CrawledAt,
        };

        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                await using var connection = await _dataSource.OpenConnectionAsync(ct);
                await connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: ct));
                return;
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < MaxRetries)
            {
                _logger.LogWarning(
                    ex,
                    "Transient DB error saving article {ArticleId}, retry {Attempt}/{MaxRetries}",
                    data.Id,
                    attempt,
                    MaxRetries);
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
            }
        }
    }

    private static bool IsTransient(Exception ex) =>
        ex is NpgsqlException or IOException or EndOfStreamException;

    private static string NormalizeMetadataJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return "{}";
        }

        try
        {
            using var _ = JsonDocument.Parse(json);
            return json;
        }
        catch (JsonException)
        {
            return "{}";
        }
    }
}
