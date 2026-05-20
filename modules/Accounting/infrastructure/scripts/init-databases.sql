-- SFMS Accounting VPS — minimal databases for standalone AccountingService deploy
-- Safe to rerun against an existing PostgreSQL cluster.
-- Also runs on first PostgreSQL container start via docker-entrypoint-initdb.d.

SET client_encoding = 'UTF8';

-- ============================================================================
-- 1. Fund balance (primary + accounting schema)
-- ============================================================================
SELECT 'CREATE DATABASE sfms_fund_balance WITH OWNER = sfms ENCODING = ''UTF8'' TEMPLATE = template0'
WHERE NOT EXISTS (
    SELECT 1 FROM pg_database WHERE datname = 'sfms_fund_balance'
)\gexec

\c sfms_fund_balance;

CREATE SCHEMA IF NOT EXISTS fund_balance;
CREATE SCHEMA IF NOT EXISTS accounting;

ALTER DATABASE sfms_fund_balance SET search_path TO fund_balance, accounting, public;

CREATE TABLE IF NOT EXISTS fund_balance.fund_admin_summaries (
    fund_id VARCHAR(50) PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    currency VARCHAR(10) NOT NULL DEFAULT 'VND',
    nav NUMERIC(19,4) NOT NULL DEFAULT 0,
    nav_date DATE NULL,
    aum NUMERIC(19,4) NOT NULL DEFAULT 0,
    aum_change_1d NUMERIC(19,4) DEFAULT 0,
    cash_pct NUMERIC(5,2) DEFAULT 0,
    investor_count INT DEFAULT 0,
    status VARCHAR(50) DEFAULT 'Active',
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by UUID NULL,
    updated_at_utc TIMESTAMPTZ NULL,
    updated_by UUID NULL,
    deleted_at_utc TIMESTAMPTZ NULL,
    deleted_by UUID NULL
);

CREATE TABLE IF NOT EXISTS fund_balance.nav_calculation_runs (
    id UUID PRIMARY KEY,
    fund_id VARCHAR(80) NOT NULL,
    fund_aggregate_id UUID NULL,
    calculation_date TIMESTAMPTZ NOT NULL,
    status VARCHAR(32) NOT NULL DEFAULT 'Completed',
    total_assets NUMERIC(18,6) NOT NULL DEFAULT 0,
    total_liabilities NUMERIC(18,6) NOT NULL DEFAULT 0,
    outstanding_shares BIGINT NOT NULL DEFAULT 0,
    nav_per_share NUMERIC(18,6) NOT NULL DEFAULT 0,
    calculated_at_utc TIMESTAMPTZ NOT NULL,
    details_json TEXT NULL
);

CREATE INDEX IF NOT EXISTS ix_nav_calc_runs_time ON fund_balance.nav_calculation_runs (calculated_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_nav_calc_runs_fund_agg ON fund_balance.nav_calculation_runs (fund_aggregate_id);

-- Accounting ORM tables (see modules/Accounting/setup-schema.sql)
CREATE TABLE IF NOT EXISTS accounting."Funds" (
    "Id" UUID PRIMARY KEY,
    "Code" VARCHAR(32) NOT NULL,
    "Name" VARCHAR(256) NOT NULL,
    "Currency" VARCHAR(3) DEFAULT 'VND',
    "IsActive" BOOLEAN DEFAULT TRUE,
    "ExtraProperties" TEXT DEFAULT '{}',
    "ConcurrencyStamp" VARCHAR(40),
    "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatorId" UUID,
    "LastModificationTime" TIMESTAMPTZ,
    "LastModifierId" UUID,
    "IsDeleted" BOOLEAN DEFAULT FALSE,
    "DeleterId" UUID,
    "DeletionTime" TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS accounting."FundShareClasses" (
    "Id" UUID PRIMARY KEY,
    "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
    "ClassCode" VARCHAR(32) NOT NULL,
    "ClassName" VARCHAR(256),
    "Currency" VARCHAR(3) DEFAULT 'VND',
    "InitialNav" DECIMAL(18,6) DEFAULT 10000,
    "OutstandingShares" BIGINT DEFAULT 0,
    "EffectiveDate" TIMESTAMPTZ NOT NULL,
    "IsActive" BOOLEAN DEFAULT TRUE,
    "ExtraProperties" TEXT DEFAULT '{}',
    "ConcurrencyStamp" VARCHAR(40),
    "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatorId" UUID,
    "LastModificationTime" TIMESTAMPTZ,
    "LastModifierId" UUID,
    "IsDeleted" BOOLEAN DEFAULT FALSE,
    "DeleterId" UUID,
    "DeletionTime" TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS accounting."Holdings" (
    "Id" UUID PRIMARY KEY,
    "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
    "SecuritySymbol" VARCHAR(16) NOT NULL,
    "SecurityType" VARCHAR(32) DEFAULT 'Stock',
    "Quantity" DECIMAL(18,6) NOT NULL DEFAULT 0,
    "CostBasis" DECIMAL(18,6),
    "HoldingDate" TIMESTAMPTZ NOT NULL,
    "ExtraProperties" TEXT DEFAULT '{}',
    "ConcurrencyStamp" VARCHAR(40),
    "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatorId" UUID,
    "LastModificationTime" TIMESTAMPTZ,
    "LastModifierId" UUID,
    "IsDeleted" BOOLEAN DEFAULT FALSE,
    "DeleterId" UUID,
    "DeletionTime" TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS accounting."Liabilities" (
    "Id" UUID PRIMARY KEY,
    "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
    "LiabilityType" VARCHAR(64) NOT NULL,
    "Amount" DECIMAL(18,6) NOT NULL DEFAULT 0,
    "Currency" VARCHAR(3) DEFAULT 'VND',
    "AccruedDate" TIMESTAMPTZ NOT NULL,
    "DueDate" TIMESTAMPTZ,
    "Status" VARCHAR(32) DEFAULT 'Pending',
    "ExtraProperties" TEXT DEFAULT '{}',
    "ConcurrencyStamp" VARCHAR(40),
    "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatorId" UUID,
    "LastModificationTime" TIMESTAMPTZ,
    "LastModifierId" UUID,
    "IsDeleted" BOOLEAN DEFAULT FALSE,
    "DeleterId" UUID,
    "DeletionTime" TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS accounting."FundFeeSchedules" (
    "Id" UUID PRIMARY KEY,
    "FundCode" VARCHAR(32) NOT NULL,
    "FundId" UUID,
    "ManagementFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0.0175,
    "CustodianFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0.0008,
    "AdminFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0,
    "AuditorFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0,
    "EffectiveFrom" TIMESTAMPTZ NOT NULL,
    "IsActive" BOOLEAN DEFAULT TRUE,
    "ExtraProperties" TEXT DEFAULT '{}',
    "ConcurrencyStamp" VARCHAR(40),
    "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatorId" UUID,
    "LastModificationTime" TIMESTAMPTZ,
    "LastModifierId" UUID,
    "IsDeleted" BOOLEAN DEFAULT FALSE,
    "DeleterId" UUID,
    "DeletionTime" TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS ix_fund_fee_schedules_code_active
    ON accounting."FundFeeSchedules" ("FundCode", "IsActive", "EffectiveFrom" DESC);

CREATE TABLE IF NOT EXISTS accounting."MarketPrices" (
    "Id" UUID PRIMARY KEY,
    "Symbol" VARCHAR(16) NOT NULL,
    "Price" DECIMAL(18,6) NOT NULL,
    "Currency" VARCHAR(3) DEFAULT 'VND',
    "Source" VARCHAR(64),
    "EffectiveDate" TIMESTAMPTZ NOT NULL,
    "RetrievedAt" TIMESTAMPTZ NOT NULL,
    "ExtraProperties" TEXT DEFAULT '{}',
    "ConcurrencyStamp" VARCHAR(40),
    "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatorId" UUID,
    "LastModificationTime" TIMESTAMPTZ,
    "LastModifierId" UUID,
    "IsDeleted" BOOLEAN DEFAULT FALSE,
    "DeleterId" UUID,
    "DeletionTime" TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS accounting."NavCalculations" (
    "Id" UUID PRIMARY KEY,
    "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
    "CalculationDate" TIMESTAMPTZ NOT NULL,
    "Status" VARCHAR(32) DEFAULT 'Pending',
    "TotalAssets" DECIMAL(18,6) NOT NULL DEFAULT 0,
    "TotalLiabilities" DECIMAL(18,6) NOT NULL DEFAULT 0,
    "OutstandingShares" BIGINT NOT NULL DEFAULT 0,
    "NavPerShare" DECIMAL(18,6) NOT NULL DEFAULT 0,
    "CalculatedAt" TIMESTAMPTZ NOT NULL,
    "DetailsJson" TEXT,
    "ExtraProperties" TEXT DEFAULT '{}',
    "ConcurrencyStamp" VARCHAR(40),
    "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CreatorId" UUID,
    "LastModificationTime" TIMESTAMPTZ,
    "LastModifierId" UUID,
    "IsDeleted" BOOLEAN DEFAULT FALSE,
    "DeleterId" UUID,
    "DeletionTime" TIMESTAMPTZ
);

-- ============================================================================
-- 2. Trading (HoldingSyncWorker reads trading.positions)
-- ============================================================================
\c postgres;

SELECT 'CREATE DATABASE sfms_trading WITH OWNER = sfms ENCODING = ''UTF8'' TEMPLATE = template0'
WHERE NOT EXISTS (
    SELECT 1 FROM pg_database WHERE datname = 'sfms_trading'
)\gexec

\c sfms_trading;

CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE SCHEMA IF NOT EXISTS trading;

ALTER DATABASE sfms_trading SET search_path TO trading, public;

CREATE TABLE IF NOT EXISTS trading.portfolios (
    portfolio_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    fund_id VARCHAR(50) NOT NULL,
    name VARCHAR(255) NOT NULL,
    base_currency VARCHAR(10) NOT NULL DEFAULT 'VND',
    status VARCHAR(50) NOT NULL DEFAULT 'Active',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_portfolios_fund_id ON trading.portfolios(fund_id);

CREATE TABLE IF NOT EXISTS trading.positions (
    portfolio_id UUID NOT NULL REFERENCES trading.portfolios(portfolio_id) ON DELETE CASCADE,
    symbol TEXT NOT NULL,
    asset_class VARCHAR(20) NOT NULL DEFAULT 'Stock',
    quantity NUMERIC(18,6) NOT NULL,
    avg_cost NUMERIC(18,6) NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (portfolio_id, symbol)
);

-- ============================================================================
-- 3. Market data (NAV price lookups)
-- ============================================================================
\c postgres;

SELECT 'CREATE DATABASE sfms_market_data WITH OWNER = sfms ENCODING = ''UTF8'' TEMPLATE = template0'
WHERE NOT EXISTS (
    SELECT 1 FROM pg_database WHERE datname = 'sfms_market_data'
)\gexec

\c sfms_market_data;

CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE SCHEMA IF NOT EXISTS market_data;

ALTER DATABASE sfms_market_data SET search_path TO market_data, public;

CREATE TABLE IF NOT EXISTS market_data.market_quotes (
    id BIGSERIAL PRIMARY KEY,
    symbol TEXT NOT NULL,
    ts_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    last_price NUMERIC(18,6) NOT NULL,
    bid NUMERIC(18,6) NULL,
    ask NUMERIC(18,6) NULL,
    volume BIGINT NULL,
    currency TEXT NOT NULL DEFAULT 'VND',
    provider TEXT NOT NULL DEFAULT 'manual',
    provider_ts_utc TIMESTAMPTZ NULL,
    sequence BIGINT NULL,
    ingested_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    ingest_id UUID NOT NULL DEFAULT gen_random_uuid()
);

CREATE INDEX IF NOT EXISTS ix_market_quotes_symbol_ts ON market_data.market_quotes(symbol, ts_utc DESC);

CREATE TABLE IF NOT EXISTS market_data.price_overrides (
    symbol TEXT PRIMARY KEY,
    override_price NUMERIC(18,6) NOT NULL,
    reason TEXT NULL,
    created_by_sub TEXT NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

\c postgres;

GRANT ALL PRIVILEGES ON DATABASE sfms_fund_balance TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_trading TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_market_data TO sfms;

SELECT 'Accounting VPS database initialization completed.' AS status;
