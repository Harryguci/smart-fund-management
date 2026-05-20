-- ============================================================================
-- SFMS Investor Management Module - Database Initialization Script
-- ============================================================================
-- This script creates all required databases for the microservices
-- Run automatically by Docker Compose on first PostgreSQL container startup
-- ============================================================================

-- Set client encoding
SET client_encoding = 'UTF8';

-- ============================================================================
-- 1. Identity Service Database
-- ============================================================================
CREATE DATABASE sfms_identity
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_identity IS 'Identity & Access Management Service - Authentication, Authorization, User Management';

-- Connect to the database and create schema
\c sfms_identity;

CREATE SCHEMA IF NOT EXISTS identity;
COMMENT ON SCHEMA identity IS 'Core identity and authentication tables';

-- Set default search path
ALTER DATABASE sfms_identity SET search_path TO identity, public;

-- ============================================================================
-- 2. Investor Profile Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_investor_profile
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_investor_profile IS 'Investor Profile Service - Investor data, bank accounts, profile management';

\c sfms_investor_profile;

CREATE SCHEMA IF NOT EXISTS investor;
COMMENT ON SCHEMA investor IS 'Investor profile and related data';

ALTER DATABASE sfms_investor_profile SET search_path TO investor, public;

-- ============================================================================
-- 3. eKYC Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_ekyc
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_ekyc IS 'eKYC Service - Electronic Know Your Customer, document verification, identity validation';

\c sfms_ekyc;

CREATE SCHEMA IF NOT EXISTS ekyc;
COMMENT ON SCHEMA ekyc IS 'eKYC verification and document processing';

ALTER DATABASE sfms_ekyc SET search_path TO ekyc, public;

-- ============================================================================
-- 4. Compliance Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_compliance
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_compliance IS 'Compliance & AML Service - Anti-Money Laundering, PEP screening, sanctions checks';

\c sfms_compliance;

CREATE SCHEMA IF NOT EXISTS compliance;
COMMENT ON SCHEMA compliance IS 'Compliance checks and risk assessment';

ALTER DATABASE sfms_compliance SET search_path TO compliance, public;

-- ============================================================================
-- 5. Fund Balance Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_fund_balance
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_fund_balance IS 'Fund Balance Service - Balance tracking, NAV calculation, portfolio valuation';

\c sfms_fund_balance;

CREATE SCHEMA IF NOT EXISTS fund_balance;
COMMENT ON SCHEMA fund_balance IS 'Fund balances, transactions, and NAV data';

ALTER DATABASE sfms_fund_balance SET search_path TO fund_balance, public;

-- Create extension for better performance on time-series data
CREATE EXTENSION IF NOT EXISTS btree_gin;

-- ============================================================================
-- 6. Market Data Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_market_data
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_market_data IS 'Market Data Service - Near real-time quotes, history, alert rules/events';

\c sfms_market_data;

CREATE SCHEMA IF NOT EXISTS market_data;
COMMENT ON SCHEMA market_data IS 'Market data symbols, quotes, and alert rules/events';

ALTER DATABASE sfms_market_data SET search_path TO market_data, public;

-- Optional extensions for indexing/time-series patterns
CREATE EXTENSION IF NOT EXISTS btree_gin;

-- ============================================================================
-- 7. Payment Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_payment
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_payment IS 'Payment Service - Deposit/withdrawal processing, bank integration, saga orchestration';

\c sfms_payment;

CREATE SCHEMA IF NOT EXISTS payment;
COMMENT ON SCHEMA payment IS 'Payment transactions and saga state';

ALTER DATABASE sfms_payment SET search_path TO payment, public;

-- Create UUID extension for idempotency keys
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- ============================================================================
-- 8. Notification Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_notification
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_notification IS 'Notification Service - Multi-channel notifications (Email, SMS, Push)';

\c sfms_notification;

CREATE SCHEMA IF NOT EXISTS notification;
COMMENT ON SCHEMA notification IS 'Notification queue, templates, and delivery logs';

ALTER DATABASE sfms_notification SET search_path TO notification, public;

-- ============================================================================
-- 9. Financial RAG Service Database (AIIntelligence)
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_rag
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_rag IS 'Financial RAG Service - Document storage, chunks, embeddings for fund Q&A';

\c sfms_rag;

CREATE EXTENSION IF NOT EXISTS vector;

CREATE SCHEMA IF NOT EXISTS rag;
COMMENT ON SCHEMA rag IS 'RAG documents, chunks, and vector embeddings';

ALTER DATABASE sfms_rag SET search_path TO rag, public;

-- ============================================================================
-- 10. Trading Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_trading
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_trading IS 'Trading Service - OMS-lite orders, executions, positions, portfolios';

\c sfms_trading;

CREATE SCHEMA IF NOT EXISTS trading;
COMMENT ON SCHEMA trading IS 'Trading OMS tables (portfolios, orders, executions, positions)';

ALTER DATABASE sfms_trading SET search_path TO trading, public;

-- ============================================================================
-- 11. Audit Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_audit
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_audit IS 'Audit Service - Comprehensive audit trails, compliance reporting, security logs';

\c sfms_audit;

CREATE SCHEMA IF NOT EXISTS audit;
COMMENT ON SCHEMA audit IS 'Audit logs and compliance reports';

ALTER DATABASE sfms_audit SET search_path TO audit, public;

-- Create extension for time-series optimization
CREATE EXTENSION IF NOT EXISTS btree_gin;
-- Note: pg_partman not available in postgres:14-alpine
-- Uncomment below if switching to full postgres image or custom build:
-- CREATE EXTENSION IF NOT EXISTS pg_partman;

-- Audit log entries (append-only; AuditService uses Dapper against this table)
CREATE TABLE IF NOT EXISTS audit_logs (
    id uuid PRIMARY KEY,
    timestamp timestamptz NOT NULL DEFAULT now(),
    user_id text NOT NULL,
    user_name text NULL,
    action text NOT NULL,
    entity_type text NOT NULL,
    entity_id text NOT NULL,
    entity_display text NULL,
    details text NULL,
    result text NULL
);

COMMENT ON TABLE audit_logs IS 'Immutable-style audit stream for admin console and integrations';

CREATE INDEX IF NOT EXISTS ix_audit_logs_timestamp_desc ON audit_logs (timestamp DESC);
CREATE INDEX IF NOT EXISTS ix_audit_logs_user_id ON audit_logs (user_id);
CREATE INDEX IF NOT EXISTS ix_audit_logs_entity ON audit_logs (entity_type, entity_id);
CREATE INDEX IF NOT EXISTS ix_audit_logs_action ON audit_logs (action);

-- ============================================================================
-- 12. Accounting Service Database
-- ============================================================================
\c postgres;

CREATE DATABASE sfms_accounting
    WITH
    OWNER = sfms
    ENCODING = 'UTF8'
    LC_COLLATE = 'en_US.utf8'
    LC_CTYPE = 'en_US.utf8'
    TABLESPACE = pg_default
    CONNECTION LIMIT = -1
    TEMPLATE = template0;

COMMENT ON DATABASE sfms_accounting IS 'Accounting Service - Fund accounting, ledger, and NAV calculations';

\c sfms_accounting;

CREATE SCHEMA IF NOT EXISTS accounting;
COMMENT ON SCHEMA accounting IS 'General ledger, chart of accounts, and financial records';

ALTER DATABASE sfms_accounting SET search_path TO accounting, public;

-- ============================================================================
-- Grant Permissions
-- ============================================================================

-- Grant all privileges to sfms user on all databases
\c postgres;
GRANT ALL PRIVILEGES ON DATABASE sfms_identity TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_investor_profile TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_ekyc TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_compliance TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_fund_balance TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_market_data TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_payment TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_notification TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_rag TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_trading TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_audit TO sfms;
GRANT ALL PRIVILEGES ON DATABASE sfms_accounting TO sfms;

-- ============================================================================
-- Create Read-Only User for Reporting (Optional)
-- ============================================================================

-- Create readonly user
CREATE USER sfms_readonly WITH PASSWORD 'sfms_readonly_2024';

-- Grant connect privileges
GRANT CONNECT ON DATABASE sfms_identity TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_investor_profile TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_ekyc TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_compliance TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_fund_balance TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_market_data TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_payment TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_notification TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_rag TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_trading TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_audit TO sfms_readonly;
GRANT CONNECT ON DATABASE sfms_accounting TO sfms_readonly;

-- Grant schema usage and select on all tables
\c sfms_identity;
GRANT USAGE ON SCHEMA identity TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA identity TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA identity GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_investor_profile;
GRANT USAGE ON SCHEMA investor TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA investor TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA investor GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_ekyc;
GRANT USAGE ON SCHEMA ekyc TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA ekyc TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA ekyc GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_compliance;
GRANT USAGE ON SCHEMA compliance TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA compliance TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA compliance GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_fund_balance;
GRANT USAGE ON SCHEMA fund_balance TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA fund_balance TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA fund_balance GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_market_data;
GRANT USAGE ON SCHEMA market_data TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA market_data TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA market_data GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_payment;
GRANT USAGE ON SCHEMA payment TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA payment TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA payment GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_notification;
GRANT USAGE ON SCHEMA notification TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA notification TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA notification GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_rag;
GRANT USAGE ON SCHEMA rag TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA rag TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA rag GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_trading;
GRANT USAGE ON SCHEMA trading TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA trading TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA trading GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_audit;
GRANT USAGE ON SCHEMA audit TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA audit TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA audit GRANT SELECT ON TABLES TO sfms_readonly;

\c sfms_accounting;
GRANT USAGE ON SCHEMA accounting TO sfms_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA accounting TO sfms_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA accounting GRANT SELECT ON TABLES TO sfms_readonly;

-- ============================================================================
-- Display Summary
-- ============================================================================

\c postgres;

SELECT
    'Database initialization completed successfully!' AS status,
    '11 databases created' AS databases,
    'All schemas configured' AS schemas,
    'Permissions granted' AS permissions;

-- List all databases
\l

-- ============================================================================
-- End of Script
-- ============================================================================
