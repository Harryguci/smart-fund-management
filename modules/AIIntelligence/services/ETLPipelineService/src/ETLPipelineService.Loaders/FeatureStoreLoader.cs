using Dapper;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Loaders;

public class FeatureStoreLoader : ILoader<TickerFeature>
{
    private const int MaxRetries = 3;

    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<FeatureStoreLoader> _logger;

    public FeatureStoreLoader(NpgsqlDataSource dataSource, ILogger<FeatureStoreLoader> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    public FeatureStoreLoader(string connectionString, ILogger<FeatureStoreLoader> logger)
        : this(NpgsqlDataSource.Create(connectionString), logger)
    {
    }

    public async Task LoadAsync(TickerFeature data, CancellationToken ct = default)
    {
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

        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                await using var connection = await _dataSource.OpenConnectionAsync(ct);
                var affected = await connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: ct));
                if (affected > 0)
                {
                    _logger.LogDebug("Saved features for {Ticker} on {Date}", data.Key.Ticker, data.Key.Date);
                }

                return;
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < MaxRetries)
            {
                _logger.LogWarning(
                    ex,
                    "Transient DB error saving {Ticker}/{Date}, retry {Attempt}/{MaxRetries}",
                    data.Key.Ticker,
                    data.Key.Date,
                    attempt,
                    MaxRetries);
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
            }
        }
    }

    private static bool IsTransient(Exception ex) =>
        ex is NpgsqlException or IOException or EndOfStreamException;
}
