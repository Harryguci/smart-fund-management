# ETL Schema Draft

**Status**: Phase 0 draft  
**Goal**: Establish the minimum schema needed to support fund, NAV, investor, and chatbot-oriented feature generation.

---

## 1. Core Tables

### `fund_snapshots`

```sql
CREATE TABLE IF NOT EXISTS ai.fund_snapshots (
    tenant_id text NOT NULL,
    fund_id text NOT NULL,
    snapshot_date date NOT NULL,
    snapshot_granularity text NOT NULL DEFAULT 'daily',
    nav numeric(20,6) NULL,
    aum numeric(20,6) NULL,
    daily_return numeric(20,8) NULL,
    week_to_date_return numeric(20,8) NULL,
    month_to_date_return numeric(20,8) NULL,
    net_fund_flow numeric(20,6) NULL,
    subscription_amount numeric(20,6) NULL,
    redemption_amount numeric(20,6) NULL,
    cash_ratio numeric(10,6) NULL,
    top_holdings_concentration numeric(10,6) NULL,
    unrealized_pnl numeric(20,6) NULL,
    realized_pnl numeric(20,6) NULL,
    risk_flags jsonb NULL,
    source_metadata jsonb NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (tenant_id, fund_id, snapshot_date, snapshot_granularity)
);
```

### `investor_cohort_snapshots`

```sql
CREATE TABLE IF NOT EXISTS ai.investor_cohort_snapshots (
    tenant_id text NOT NULL,
    fund_id text NOT NULL,
    cohort_id text NOT NULL,
    cohort_name text NOT NULL,
    snapshot_date date NOT NULL,
    investor_count integer NOT NULL DEFAULT 0,
    active_investor_count integer NOT NULL DEFAULT 0,
    new_investor_count integer NOT NULL DEFAULT 0,
    retained_investor_count integer NOT NULL DEFAULT 0,
    average_ticket_size numeric(20,6) NULL,
    net_fund_flow numeric(20,6) NULL,
    subscription_count integer NOT NULL DEFAULT 0,
    redemption_count integer NOT NULL DEFAULT 0,
    compliance_summary_json jsonb NULL,
    source_metadata jsonb NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (tenant_id, fund_id, cohort_id, snapshot_date)
);
```

### `portfolio_snapshots`

```sql
CREATE TABLE IF NOT EXISTS ai.portfolio_snapshots (
    tenant_id text NOT NULL,
    fund_id text NOT NULL,
    snapshot_date date NOT NULL,
    asset_class text NOT NULL,
    position_count integer NOT NULL DEFAULT 0,
    market_value numeric(20,6) NULL,
    cost_basis numeric(20,6) NULL,
    unrealized_pnl numeric(20,6) NULL,
    realized_pnl numeric(20,6) NULL,
    exposure_percent numeric(10,6) NULL,
    concentration_risk numeric(10,6) NULL,
    top_holdings_json jsonb NULL,
    source_metadata jsonb NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (tenant_id, fund_id, snapshot_date, asset_class)
);
```

### `sentiment_snapshots`

```sql
CREATE TABLE IF NOT EXISTS ai.sentiment_snapshots (
    tenant_id text NOT NULL,
    target_type text NOT NULL,
    target_id text NOT NULL,
    snapshot_date date NOT NULL,
    sentiment_score numeric(10,6) NULL,
    sentiment_count integer NOT NULL DEFAULT 0,
    confidence numeric(10,6) NULL,
    source_count integer NOT NULL DEFAULT 0,
    positive_mention_count integer NOT NULL DEFAULT 0,
    negative_mention_count integer NOT NULL DEFAULT 0,
    neutral_mention_count integer NOT NULL DEFAULT 0,
    summary_text text NULL,
    source_metadata jsonb NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (tenant_id, target_type, target_id, snapshot_date)
);
```

### `narrative_documents`

```sql
CREATE TABLE IF NOT EXISTS ai.narrative_documents (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id text NOT NULL,
    fund_id text NOT NULL,
    document_type text NOT NULL,
    title text NOT NULL,
    body text NOT NULL,
    language text NULL,
    tags text[] NOT NULL DEFAULT '{}',
    published_at timestamptz NULL,
    effective_from timestamptz NULL,
    effective_to timestamptz NULL,
    source_metadata jsonb NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now()
);
```

### `etl_watermarks`

```sql
CREATE TABLE IF NOT EXISTS ai.etl_watermarks (
    pipeline_name text NOT NULL,
    provider_name text NOT NULL,
    tenant_id text NULL,
    fund_id text NULL,
    watermark_type text NOT NULL,
    watermark_value text NOT NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (pipeline_name, provider_name, tenant_id, fund_id, watermark_type)
);
```

### `etl_rejections`

```sql
CREATE TABLE IF NOT EXISTS ai.etl_rejections (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    pipeline_name text NOT NULL,
    source_name text NOT NULL,
    tenant_id text NULL,
    fund_id text NULL,
    source_entity text NOT NULL,
    source_key text NULL,
    reason_code text NOT NULL,
    reason_message text NOT NULL,
    payload jsonb NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);
```

---

## 2. Notes

- Keep the raw landing tables separate from the canonical tables above.
- Use `jsonb` for source metadata so each provider can preserve its own provenance fields.
- Keep vector embeddings in a separate table and link them back to `narrative_documents`.
- Apply row-level access control by tenant in the service layer first, and in database policies where practical.

