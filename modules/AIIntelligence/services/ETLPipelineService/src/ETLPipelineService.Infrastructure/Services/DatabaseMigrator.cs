using Dapper;
using ETLPipelineService.Infrastructure;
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

        var defaultConnection = _configuration.GetNormalizedConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(defaultConnection))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        }

        await EnsureDatabaseExistsAsync(defaultConnection, "DefaultConnection");

        var useNewsApi = !_configuration.GetValue("NewsCrawler:UseDatabase", false);

        var optionalConnectionStrings = new List<(string Name, string? Value)>
        {
            ("MarketDataConnection", _configuration.GetNormalizedConnectionString("MarketDataConnection")),
            ("FundBalanceConnection", _configuration.GetNormalizedConnectionString("FundBalanceConnection")),
        };

        if (!useNewsApi)
        {
            optionalConnectionStrings.Add(("NewsCrawlerConnection", _configuration.GetNormalizedConnectionString("NewsCrawlerConnection")));
        }
        else
        {
            _logger.LogInformation(
                "NewsCrawler:UseDatabase is false — skipping local NewsCrawler database bootstrap");
        }

        foreach (var (name, value) in optionalConnectionStrings)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            try
            {
                await EnsureDatabaseExistsAsync(value, name);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Skipping optional database bootstrap for {ConnectionName}", name);
            }
        }

        // Now setup the Feature Store table in the Default database
        var defaultBuilder = new NpgsqlConnectionStringBuilder(defaultConnection);
        using var targetConn = new NpgsqlConnection(defaultBuilder.ToString());
        await targetConn.OpenAsync();

        _logger.LogInformation("Creating tables in {DbName}...", defaultBuilder.Database);

        await targetConn.ExecuteAsync("CREATE EXTENSION IF NOT EXISTS vector;");
        await targetConn.ExecuteAsync("CREATE EXTENSION IF NOT EXISTS pgcrypto;");
        await targetConn.ExecuteAsync("CREATE SCHEMA IF NOT EXISTS ai;");
        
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

        await targetConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS etl_news_articles (
                id UUID PRIMARY KEY,
                url TEXT NOT NULL,
                source TEXT,
                title TEXT,
                summary TEXT,
                content TEXT,
                author TEXT,
                tickers TEXT[] NOT NULL DEFAULT ARRAY[]::TEXT[],
                tags TEXT[] NOT NULL DEFAULT ARRAY[]::TEXT[],
                metadata JSONB,
                published_at TIMESTAMP WITH TIME ZONE,
                crawled_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ingested_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
            );");

        await targetConn.ExecuteAsync(@"
            CREATE INDEX IF NOT EXISTS ix_etl_news_articles_url ON etl_news_articles (url);
            CREATE INDEX IF NOT EXISTS ix_etl_news_articles_crawled_at ON etl_news_articles (crawled_at DESC);");

        await targetConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS ai.fund_snapshots (
                tenant_id TEXT NOT NULL,
                fund_id TEXT NOT NULL,
                snapshot_date DATE NOT NULL,
                snapshot_granularity TEXT NOT NULL DEFAULT 'daily',
                nav NUMERIC(20,6) NULL,
                aum NUMERIC(20,6) NULL,
                daily_return NUMERIC(20,8) NULL,
                week_to_date_return NUMERIC(20,8) NULL,
                month_to_date_return NUMERIC(20,8) NULL,
                net_fund_flow NUMERIC(20,6) NULL,
                subscription_amount NUMERIC(20,6) NULL,
                redemption_amount NUMERIC(20,6) NULL,
                cash_ratio NUMERIC(10,6) NULL,
                top_holdings_concentration NUMERIC(10,6) NULL,
                unrealized_pnl NUMERIC(20,6) NULL,
                realized_pnl NUMERIC(20,6) NULL,
                risk_flags JSONB NULL,
                source_metadata JSONB NOT NULL,
                processed_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                PRIMARY KEY (tenant_id, fund_id, snapshot_date, snapshot_granularity)
            );");

        await targetConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS ai.investor_cohort_snapshots (
                tenant_id TEXT NOT NULL,
                fund_id TEXT NOT NULL,
                cohort_id TEXT NOT NULL,
                cohort_name TEXT NOT NULL,
                snapshot_date DATE NOT NULL,
                investor_count INTEGER NOT NULL DEFAULT 0,
                active_investor_count INTEGER NOT NULL DEFAULT 0,
                new_investor_count INTEGER NOT NULL DEFAULT 0,
                retained_investor_count INTEGER NOT NULL DEFAULT 0,
                average_ticket_size NUMERIC(20,6) NULL,
                net_fund_flow NUMERIC(20,6) NULL,
                subscription_count INTEGER NOT NULL DEFAULT 0,
                redemption_count INTEGER NOT NULL DEFAULT 0,
                compliance_summary_json JSONB NULL,
                source_metadata JSONB NOT NULL,
                processed_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                PRIMARY KEY (tenant_id, fund_id, cohort_id, snapshot_date)
            );");

        await targetConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS ai.narrative_documents (
                document_key TEXT NOT NULL PRIMARY KEY,
                tenant_id TEXT NOT NULL,
                fund_id TEXT NOT NULL,
                document_type TEXT NOT NULL,
                title TEXT NOT NULL,
                summary_text TEXT NULL,
                body TEXT NOT NULL,
                language TEXT NULL,
                tags TEXT[] NOT NULL DEFAULT '{}',
                published_at TIMESTAMPTZ NULL,
                effective_from TIMESTAMPTZ NULL,
                effective_to TIMESTAMPTZ NULL,
                source_metadata JSONB NOT NULL,
                processed_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );");

        await targetConn.ExecuteAsync(@"
            ALTER TABLE ai.narrative_documents
            ADD COLUMN IF NOT EXISTS summary_text TEXT NULL;");

        await targetConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS ai.etl_watermarks (
                pipeline_name TEXT NOT NULL,
                provider_name TEXT NOT NULL,
                tenant_id TEXT NULL,
                fund_id TEXT NULL,
                watermark_type TEXT NOT NULL,
                watermark_value TEXT NOT NULL,
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                PRIMARY KEY (pipeline_name, provider_name, tenant_id, fund_id, watermark_type)
            );");

        await targetConn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS ai.etl_rejections (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                pipeline_name TEXT NOT NULL,
                source_name TEXT NOT NULL,
                tenant_id TEXT NULL,
                fund_id TEXT NULL,
                source_entity TEXT NOT NULL,
                source_key TEXT NULL,
                reason_code TEXT NOT NULL,
                reason_message TEXT NOT NULL,
                payload JSONB NULL,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );");


        // Initialize source tables in MarketData database
        var marketCs = _configuration.GetNormalizedConnectionString("MarketDataConnection");
        if (string.IsNullOrWhiteSpace(marketCs))
        {
            _logger.LogWarning("MarketDataConnection not configured — skipping market_data bootstrap");
        }
        else
        {
        var marketBuilder = new NpgsqlConnectionStringBuilder(marketCs);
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
        var quoteCount = await marketConn.ExecuteScalarAsync<int>(@"
            SELECT CASE
                WHEN to_regclass('market_data.market_quotes') IS NULL THEN 0
                ELSE (SELECT COUNT(*) FROM market_data.market_quotes)
            END;");
        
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
        }

        if (!useNewsApi)
        {
            // Initialize source tables in NewsCrawler database
            var newsCs = _configuration.GetNormalizedConnectionString("NewsCrawlerConnection");
            if (string.IsNullOrWhiteSpace(newsCs))
            {
                _logger.LogWarning("NewsCrawlerConnection not configured — skipping news DB bootstrap");
            }
            else
            {
            var newsBuilder = new NpgsqlConnectionStringBuilder(newsCs);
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
            }
        }

        _logger.LogInformation("Migration completed successfully.");
    }

    private async Task EnsureDatabaseExistsAsync(string connectionString, string connectionName)
    {
        var builder = new NpgsqlConnectionStringBuilder(ConnectionStringNormalizer.ToNpgsql(connectionString));
        var targetDb = builder.Database;

        builder.Database = "postgres";
        using var conn = new NpgsqlConnection(builder.ToString());
        await conn.OpenAsync();

        var dbExists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS (SELECT 1 FROM pg_database WHERE datname = @dbName)",
            new { dbName = targetDb });

        if (!dbExists)
        {
            _logger.LogInformation("Creating database {DbName} for {ConnectionName}...", targetDb, connectionName);
            await conn.ExecuteAsync($"CREATE DATABASE \"{targetDb}\"");
        }
    }
}



