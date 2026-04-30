-- Connect to the default 'postgres' database to create others
-- NOTE: Run these commands as the 'sfms' user or 'postgres' user

CREATE DATABASE "SmartFund_ETL";
CREATE DATABASE "SmartFund_MarketData";
CREATE DATABASE "SmartFund_NewsCrawler";

-- Connect to SmartFund_ETL to create the Feature Store table
\c "SmartFund_ETL"

CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE IF NOT EXISTS TickerFeatures (
    Ticker VARCHAR(20) PRIMARY KEY,
    LastUpdated TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    PriceChange1D DECIMAL,
    Volatility30D DECIMAL,
    RSI14 DECIMAL,
    SentimentScore DECIMAL,
    NewsEmbedding vector(1024), -- Assuming BGE-Large (1024 dims)
    Metadata JSONB
);

CREATE INDEX IF NOT EXISTS idx_ticker_features_sentiment ON TickerFeatures (SentimentScore);

-- Optional: Create some mock data in source databases if they are empty
\c "SmartFund_MarketData"
CREATE TABLE IF NOT EXISTS MarketData (
    Symbol VARCHAR(20),
    TradingDate TIMESTAMP WITH TIME ZONE,
    ClosePrice DECIMAL,
    Volume BIGINT
);

\c "SmartFund_NewsCrawler"
CREATE TABLE IF NOT EXISTS NewsArticles (
    Id SERIAL PRIMARY KEY,
    Ticker VARCHAR(20),
    Title TEXT,
    Content TEXT,
    PublishDate TIMESTAMP WITH TIME ZONE
);
