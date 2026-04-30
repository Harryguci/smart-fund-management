using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Infrastructure.Services;

public class DatabaseMigrator
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseMigrator> _logger;

    public DatabaseMigrator(IConfiguration configuration, ILogger<DatabaseMigrator> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task MigrateAsync()
    {
        _logger.LogInformation("Starting database migration...");

        var connectionStrings = new[]
        {
            _configuration.GetConnectionString("DefaultConnection"),
            _configuration.GetConnectionString("MarketDataConnection"),
            _configuration.GetConnectionString("NewsCrawlerConnection")
        };

        foreach (var connString in connectionStrings)
        {
            if (string.IsNullOrEmpty(connString)) continue;

            var builder = new NpgsqlConnectionStringBuilder(connString);
            var targetDb = builder.Database;

            // Connect to 'postgres' first to create the target database if it doesn't exist
            builder.Database = "postgres";
            using var conn = new NpgsqlConnection(builder.ToString());
            await conn.OpenAsync();

            var dbExists = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS (SELECT 1 FROM pg_database WHERE datname = @dbName)",
                new { dbName = targetDb });

            if (!dbExists)
            {
                _logger.LogInformation("Creating database {DbName}...", targetDb);
                await conn.ExecuteAsync($"CREATE DATABASE \"{targetDb}\"");
            }
        }

        // Now setup the Feature Store table in the Default database
        var defaultBuilder = new NpgsqlConnectionStringBuilder(_configuration.GetConnectionString("DefaultConnection"));
        using var targetConn = new NpgsqlConnection(defaultBuilder.ToString());
        await targetConn.OpenAsync();

        _logger.LogInformation("Creating tables in {DbName}...", defaultBuilder.Database);

        await targetConn.ExecuteAsync("CREATE EXTENSION IF NOT EXISTS vector;");
        await targetConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS TickerFeatures (
                Ticker VARCHAR(20) PRIMARY KEY,
                LastUpdated TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
                PriceChange1D DECIMAL,
                Volatility30D DECIMAL,
                RSI14 DECIMAL,
                SentimentScore DECIMAL,
                NewsEmbedding vector(1024),
                Metadata JSONB
            );");

        // Initialize source tables in MarketData database
        var marketBuilder = new NpgsqlConnectionStringBuilder(_configuration.GetConnectionString("MarketDataConnection"));
        using var marketConn = new NpgsqlConnection(marketBuilder.ToString());
        await marketConn.OpenAsync();
        await marketConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS eod_bars (
                symbol VARCHAR(20),
                bar_date TIMESTAMP WITH TIME ZONE,
                open DECIMAL,
                high DECIMAL,
                low DECIMAL,
                close DECIMAL,
                volume BIGINT
            );");

        // Add some mock seed data if empty
        var rowCount = await marketConn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM eod_bars");
        if (rowCount == 0)
        {
            _logger.LogInformation("Seeding mock market data...");
            await marketConn.ExecuteAsync(@"
                INSERT INTO eod_bars (symbol, bar_date, open, high, low, close, volume) VALUES
                ('AAPL', CURRENT_TIMESTAMP, 150.00, 155.00, 149.00, 153.00, 1000000),
                ('MSFT', CURRENT_TIMESTAMP, 300.00, 305.00, 298.00, 302.00, 500000),
                ('GOOG', CURRENT_TIMESTAMP, 2800.00, 2850.00, 2790.00, 2820.00, 100000);");
        }


        // Initialize source tables in NewsCrawler database
        var newsBuilder = new NpgsqlConnectionStringBuilder(_configuration.GetConnectionString("NewsCrawlerConnection"));
        using var newsConn = new NpgsqlConnection(newsBuilder.ToString());
        await newsConn.OpenAsync();
        await newsConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS crawled_articles (
                id SERIAL PRIMARY KEY,
                url TEXT,
                source VARCHAR(100),
                title TEXT,
                summary TEXT,
                content TEXT,
                tickers TEXT,
                published_at TIMESTAMP WITH TIME ZONE,
                crawled_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
            );");

        // Add some mock seed data if empty
        var newsCount = await newsConn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM crawled_articles");
        if (newsCount == 0)
        {
            _logger.LogInformation("Seeding mock news data...");
            await newsConn.ExecuteAsync(@"
                INSERT INTO crawled_articles (url, source, title, summary, content, tickers, published_at) VALUES
                ('https://news.com/1', 'Reuters', 'AAPL hits record high', 'Apple stock price increased today.', 'Full content about Apple...', 'AAPL', CURRENT_TIMESTAMP),
                ('https://news.com/2', 'Bloomberg', 'Tech sector growth', 'Tech stocks are seeing massive inflows.', 'General tech news...', 'AAPL,MSFT,GOOG', CURRENT_TIMESTAMP);");
        }

        _logger.LogInformation("Migration completed successfully.");
    }
}



