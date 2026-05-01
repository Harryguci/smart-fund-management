using Dapper;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Extractors;

public class NewsExtractor : IExtractor<RawArticle>
{
    private readonly string _connectionString;
    private readonly ILogger<NewsExtractor> _logger;

    public NewsExtractor(string connectionString, ILogger<NewsExtractor> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    public async IAsyncEnumerable<RawArticle> ExtractAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        _logger.LogInformation("Starting extraction from NewsCrawler database");

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = @"
            SELECT 
                id as Id, 
                url as Url, 
                source as Source, 
                title as Title, 
                summary as Summary, 
                content as Content, 
                author as Author,
                tickers as Tickers, 
                published_at as PublishedAt, 
                crawled_at as CrawledAt
            FROM crawled_articles
            ORDER BY crawled_at DESC";

        using var reader = await connection.ExecuteReaderAsync(sql);
        var rowParser = reader.GetRowParser<RawArticle>();

        while (await reader.ReadAsync(ct))
        {
            yield return rowParser(reader);
        }

        _logger.LogInformation("Extraction completed");
    }
}
