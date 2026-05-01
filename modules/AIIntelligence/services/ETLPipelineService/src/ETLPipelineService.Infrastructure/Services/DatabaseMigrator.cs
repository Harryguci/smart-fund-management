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
        
        // Self-healing: Drop if old structure (missing 'date' column)
        var tableExists = await targetConn.ExecuteScalarAsync<bool>(@"
            SELECT EXISTS (
                SELECT 1 FROM information_schema.tables 
                WHERE table_name = 'ticker_features'
            );");

        var hasDate = await targetConn.ExecuteScalarAsync<bool>(@"
            SELECT EXISTS (
                SELECT 1 FROM information_schema.columns 
                WHERE table_name = 'ticker_features' AND column_name = 'date'
            );");
        
        if (tableExists && !hasDate) 
        {
            _logger.LogWarning("Old ticker_features table detected. Dropping and recreating...");
            await targetConn.ExecuteAsync("DROP TABLE IF EXISTS ticker_features;");
        }


        await targetConn.ExecuteAsync(@"

            CREATE TABLE IF NOT EXISTS ticker_features (
                ticker VARCHAR(20),
                date DATE,
                rsi_14 DECIMAL,
                macd DECIMAL,
                sentiment_score DECIMAL,
                embedding vector(1024),
                processed_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
                PRIMARY KEY (ticker, date)
            );");


        // Initialize source tables in MarketData database
        var marketBuilder = new NpgsqlConnectionStringBuilder(_configuration.GetConnectionString("MarketDataConnection"));
        using var marketConn = new NpgsqlConnection(marketBuilder.ToString());
        await marketConn.OpenAsync();
        
        await marketConn.ExecuteAsync("CREATE SCHEMA IF NOT EXISTS market_data;");
        
        await marketConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS market_data.eod_bars (
                id BIGSERIAL PRIMARY KEY,
                provider TEXT NOT NULL DEFAULT 'eoddata',
                exchange TEXT NOT NULL DEFAULT 'HOSE',
                symbol TEXT NOT NULL,
                bar_date DATE NOT NULL,
                open_price NUMERIC(18,6) NOT NULL,
                high_price NUMERIC(18,6) NOT NULL,
                low_price NUMERIC(18,6) NOT NULL,
                close_price NUMERIC(18,6) NOT NULL,
                volume BIGINT NULL,
                currency TEXT NULL DEFAULT 'VND',
                source_ts_utc TIMESTAMPTZ NULL,
                ingested_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                UNIQUE (provider, exchange, symbol, bar_date)
            );");

        // Diagnostic: Check actual row counts
        var eodCount = await marketConn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM market_data.eod_bars");
        var quoteCount = await marketConn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM market_data.market_quotes");
        
        _logger.LogInformation("Market Data Probe: eod_bars={EodCount}, market_quotes={QuoteCount}", eodCount, quoteCount);

        // Add some mock seed data if empty
        if (eodCount == 0 && quoteCount == 0)
        {
            _logger.LogInformation("Seeding mock market data...");
            await marketConn.ExecuteAsync(@"
                INSERT INTO market_data.eod_bars (symbol, bar_date, open_price, high_price, low_price, close_price, volume, provider, exchange) VALUES
                ('AAPL', CURRENT_DATE, 150.00, 155.00, 149.00, 153.00, 1000000, 'eoddata', 'NASDAQ'),
                ('MSFT', CURRENT_DATE, 300.00, 305.00, 298.00, 302.00, 500000, 'eoddata', 'NASDAQ'),
                ('GOOG', CURRENT_DATE, 2800.00, 2850.00, 2790.00, 2820.00, 100000, 'eoddata', 'NASDAQ');");
        }





        // Initialize source tables in NewsCrawler database
        var newsBuilder = new NpgsqlConnectionStringBuilder(_configuration.GetConnectionString("NewsCrawlerConnection"));
        using var newsConn = new NpgsqlConnection(newsBuilder.ToString());
        await newsConn.OpenAsync();

        // Self-healing: Check if crawled_articles exists but missing 'author' column
        var authorExists = await newsConn.ExecuteScalarAsync<bool>(@"
            SELECT EXISTS (
                SELECT 1 FROM information_schema.columns 
                WHERE table_name = 'crawled_articles' AND column_name = 'author'
            );");
        
        var newsTableExists = await newsConn.ExecuteScalarAsync<bool>(@"
            SELECT EXISTS (
                SELECT 1 FROM information_schema.tables 
                WHERE table_name = 'crawled_articles'
            );");

        if (newsTableExists && !authorExists)
        {
            _logger.LogWarning("Incomplete crawled_articles table detected. Dropping and recreating...");
            await newsConn.ExecuteAsync("DROP TABLE IF EXISTS crawled_articles;");
        }

        await newsConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS crawled_articles (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                url TEXT UNIQUE NOT NULL,
                source VARCHAR(100) NOT NULL,
                title TEXT NOT NULL,
                summary TEXT,
                content TEXT,
                author VARCHAR(256),
                published_at TIMESTAMP,
                crawled_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                tickers TEXT[],
                tags TEXT[],
                thumbnail_url TEXT,
                file_path TEXT,
                metadata JSONB
            );

            CREATE TABLE IF NOT EXISTS crawl_jobs (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                started_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                finished_at TIMESTAMP,
                status VARCHAR(32) DEFAULT 'running',
                pages_crawled INTEGER DEFAULT 0,
                articles_found INTEGER DEFAULT 0,
                articles_new INTEGER DEFAULT 0,
                articles_failed INTEGER DEFAULT 0,
                error_message TEXT,
                trigger VARCHAR(32) DEFAULT 'scheduler'
            );");

        // Add some mock seed data if empty
        var newsCount = await newsConn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM crawled_articles");
        if (newsCount == 0)
        {
            _logger.LogInformation("Seeding mock news data...");
            await newsConn.ExecuteAsync(@"
                INSERT INTO crawled_articles (url, source, title, summary, content, tickers, published_at) VALUES
                ('https://news.com/1', 'Reuters', 'AAPL hits record high', 'Apple stock price increased today.', 'Full content about Apple...', ARRAY['AAPL'], CURRENT_TIMESTAMP),
                ('https://news.com/2', 'Bloomberg', 'Tech sector growth', 'Tech stocks are seeing massive inflows.', 'General tech news...', ARRAY['AAPL','MSFT','GOOG'], CURRENT_TIMESTAMP);");
        }

        _logger.LogInformation("Migration completed successfully.");
    }
}



