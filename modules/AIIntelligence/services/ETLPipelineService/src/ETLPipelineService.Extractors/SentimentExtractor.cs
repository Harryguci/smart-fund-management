using Dapper;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Extractors;

public class SentimentExtractor : IExtractor<RawSentimentData>
{
    private readonly string _connectionString;
    private readonly ILogger<SentimentExtractor> _logger;

    public SentimentExtractor(string connectionString, ILogger<SentimentExtractor> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    public async IAsyncEnumerable<RawSentimentData> ExtractAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        _logger.LogInformation("Starting extraction from SentimentAnalysis database");

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = @"
            SELECT 
                ticker as Ticker, 
                sentiment as Sentiment, 
                confidence as Confidence, 
                bullish_score as BullishScore, 
                bearish_score as BearishScore, 
                neutral_score as NeutralScore, 
                article_url as ArticleUrl, 
                published_at as PublishedAt
            FROM sentiment_results
            ORDER BY published_at DESC";

        using var reader = await connection.ExecuteReaderAsync(sql);
        var rowParser = reader.GetRowParser<RawSentimentData>();

        while (await reader.ReadAsync(ct))
        {
            yield return rowParser(reader);
        }

        _logger.LogInformation("Extraction completed");
    }
}
