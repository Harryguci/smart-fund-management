using Dapper;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Loaders;

public class FeatureStoreLoader : ILoader<TickerFeature>
{
    private readonly string _connectionString;
    private readonly ILogger<FeatureStoreLoader> _logger;

    public FeatureStoreLoader(string connectionString, ILogger<FeatureStoreLoader> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    public async Task LoadAsync(TickerFeature data, CancellationToken ct = default)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = @"
            INSERT INTO ticker_features (
                ticker, 
                date, 
                rsi_14, 
                macd, 
                sentiment_score, 
                embedding, 
                processed_at
            ) VALUES (
                @Ticker, 
                @Date, 
                @Rsi14, 
                @Macd, 
                @SentimentScore, 
                @Embedding::vector, 
                @ProcessedAt
            )
            ON CONFLICT (ticker, date) DO UPDATE SET
                rsi_14 = EXCLUDED.rsi_14,
                macd = EXCLUDED.macd,
                sentiment_score = EXCLUDED.sentiment_score,
                embedding = EXCLUDED.embedding,
                processed_at = EXCLUDED.processed_at";


        var parameters = new
        {
            Ticker = data.Key.Ticker,
            Date = data.Key.Date,
            Rsi14 = data.Rsi14,
            Macd = data.Macd,
            SentimentScore = data.SentimentScore,
            Embedding = data.Embedding,
            ProcessedAt = data.ProcessedAt
        };

        var affected = await connection.ExecuteAsync(sql, parameters);
        if (affected > 0)
        {
            _logger.LogDebug("Saved features for {Ticker} on {Date}", data.Key.Ticker, data.Key.Date);
        }
    }
}

