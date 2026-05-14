# ETL Source-to-Target Mapping

**Status**: Phase 0 draft  
**Scope**: Foundation mapping for fund, NAV, investor, market, news, sentiment, and narrative data

---

## 1. Source Systems

| Source | Database / Service | Purpose |
|---|---|---|
| Market Data | `sfms_market_data` / Market Data service | Quotes, bars, symbols |
| News | `smartfund_crawler` / NewsCrawlerService | Crawled financial articles |
| Sentiment | SentimentAnalysisService | Article and ticker sentiment |
| Fund Balance | `sfms_fund_balance` / FundBalanceService | NAV, balances, flows, valuation |
| Investor Profile | `sfms_investor_profile` / InvestorProfileService | Investor profiles and statuses |
| Trading | `sfms_trading` / TradingService | Portfolios, positions, executions |
| Documents | `FinancialRAGService` | Fund PDFs and knowledge documents |

---

## 2. Canonical Targets

| Target | Purpose |
|---|---|
| `market_bar_snapshots` | Normalized market bars and quotes |
| `news_article_snapshots` | Normalized article metadata and content |
| `fund_snapshots` | Daily or intraday fund state |
| `investor_cohort_snapshots` | Tenant-safe investor aggregates |
| `portfolio_snapshots` | Fund portfolio composition and exposure |
| `sentiment_snapshots` | Ticker / fund sentiment aggregates |
| `narrative_documents` | Chatbot-ready explanation text |
| `etl_watermarks` | Incremental checkpoint tracking |
| `etl_rejections` | Invalid or quarantined records |

---

## 3. Source-to-Target Rules

### Market Data

| Source field | Target field | Notes |
|---|---|---|
| symbol | `market_bar_snapshots.symbol` | Normalize to uppercase |
| exchange | `market_bar_snapshots.exchange` | Source exchange or provider exchange |
| bar_date | `market_bar_snapshots.bar_date` | Use date component only |
| open/high/low/close | price fields | Preserve numeric precision |
| volume | `market_bar_snapshots.volume` | Nullable |

### News

| Source field | Target field | Notes |
|---|---|---|
| url | `news_article_snapshots.url` | Unique natural key |
| source | `news_article_snapshots.source_name` | Publication or crawler source |
| title | `news_article_snapshots.title` | Preserve original title |
| summary/content | `news_article_snapshots.summary/content` | Keep both if present |
| tickers | `news_article_snapshots.tickers` | Normalize ticker list |
| published_at | `news_article_snapshots.published_at` | Prefer source timestamp |

### Fund Balance

| Source domain | Target field | Notes |
|---|---|---|
| NAV | `fund_snapshots.nav` | Core chatbot fact |
| AUM / net assets | `fund_snapshots.aum` | Optional if available |
| subscriptions | `fund_snapshots.subscription_amount` | Track inflow |
| redemptions | `fund_snapshots.redemption_amount` | Track outflow |
| net flow | `fund_snapshots.net_fund_flow` | Derived if not provided |
| holdings | `fund_snapshots.top_holdings_concentration` | Derived concentration metric |

### Investor Profile

| Source domain | Target field | Notes |
|---|---|---|
| investor status | `investor_cohort_snapshots.compliance_summary_json` | Aggregate only |
| investor counts | `investor_cohort_snapshots.investor_count` | Cohort level |
| activity bands | `investor_cohort_snapshots.active_investor_count` | No raw PII |
| transaction totals | `investor_cohort_snapshots.net_fund_flow` | Aggregate only |

### Trading

| Source domain | Target field | Notes |
|---|---|---|
| positions | `portfolio_snapshots.position_count` | Count of positions |
| market value | `portfolio_snapshots.market_value` | Portfolio valuation |
| cost basis | `portfolio_snapshots.cost_basis` | Basis for gains/loss |
| unrealized PnL | `portfolio_snapshots.unrealized_pnl` | Derived or sourced |
| realized PnL | `portfolio_snapshots.realized_pnl` | Derived or sourced |

### Sentiment

| Source domain | Target field | Notes |
|---|---|---|
| sentiment score | `sentiment_snapshots.sentiment_score` | Range should be standardized |
| article count | `sentiment_snapshots.sentiment_count` | Volume indicator |
| confidence | `sentiment_snapshots.confidence` | Model/provider confidence |
| source count | `sentiment_snapshots.source_count` | Coverage metric |

### Narrative Documents

| Source domain | Target field | Notes |
|---|---|---|
| title/body | `narrative_documents.title/body` | Chunk later for embeddings |
| tags | `narrative_documents.tags` | Useful for routing |
| effective dates | `narrative_documents.effective_from/effective_to` | Supports versioning |

---

## 4. Ingestion Rules

1. Prefer idempotent upserts on natural keys.
2. Store source metadata with every canonical row.
3. Reject malformed records into `etl_rejections`.
4. Track incremental progress in `etl_watermarks`.
5. Separate raw, canonical, and vectorized outputs.

