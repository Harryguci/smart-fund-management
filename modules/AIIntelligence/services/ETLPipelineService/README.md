# ETL Pipeline Service (.NET 10)

This service is SmartFund's **canonical data ingestion and feature engineering layer**. It pulls operational and market data from upstream databases (and optionally HTTP APIs), normalizes what it needs for AI workloads, attaches **vector embeddings** where modeled, and **loads** structured rows into a PostgreSQL feature store (**`SmartFund_ETL`** by default) under the **`ai`** schema.

Downstream consumers (notably **[Financial RAG](../FinancialRAGService/README.md)** via `ETL_DATABASE_URL`) read those tables for fund Q&A, blended with vector retrieval from documents.

---

## Low-memory VPS (e.g. 4GB IM host)

Market/news pipelines load a local **ONNX** model (~1.5GB RSS) and can **OOM-kill** the container (exit 137) when Quartz runs at `:00` / `:30`.

On small VPS hosts, set:

```env
PipelineScheduling__EnableEmbeddingPipelines=false
```

This skips **market-data** and **news-data** Quartz jobs (and manual triggers for those names). **fund-balance**, **investor-cohort**, and **narrative-docs** still run — they are what Financial RAG reads from `SmartFund_ETL`.

Also add **swap** (2GB+) on the VPS and point `NewsCrawler__ApiBaseUrl` at the gateway news service (`http://152.42.254.211:8007`).

**Recommended:** run ETL on a **developer machine** with embeddings enabled; keep Postgres on IM VPS.

```powershell
# From repo root (after sfms-network exists)
copy env.local-ai-services.example modules\AIIntelligence\services\ETLPipelineService\.env
.\etc\scripts\start-local-ai-stack.ps1 -Build
# Or only ETL:
cd modules\AIIntelligence\services\ETLPipelineService
docker compose -f docker-compose.local.yml up -d --build
```

Expose via ngrok: `docker-compose.local-ai-tunnel.yml` proxies `/api/etl/*` → local `:5202`. Set **`LOCAL_AI_TUNNEL_URL`** on gateway VPS (`docker-compose.gateway.yml`). IM VPS **`docker-compose.yml`** no longer starts ETL under `--profile apps` (use `--profile etl-on-im-vps` only if you must run on VPS).

---

## Getting started

From **`src/ETLPipelineService.Api`**:

```powershell
dotnet run -- --migrate   # bootstrap DB + ai schema (first time / schema updates)
dotnet run                # API on http://localhost:5202 + Quartz scheduler
```

Quick manual checks:

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/market-data"
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/news-data"
```

More triggers and replay query parameters: [Manual triggers and replay](#manual-triggers-and-replay).

---

## Architecture

| Concern | Technology |
|---------|------------|
| Host | .NET 10 Minimal API (`ETLPipelineService.Api`) |
| DAG-style concurrency | **TPL Dataflow** (`TransformBlock` / `ActionBlock`, linked pipelines) |
| Feature store OLTP | **Dapper + Npgsql** → PostgreSQL + **pgvector** |
| Scheduling | **Quartz.NET** (cron triggers per pipeline) |
| Cross-service fan-out | **RabbitMQ** (news enrichment requests after ticker features load) |
| Incremental processing | **`ai.etl_watermarks`** via `IPipelineCheckpointStore` / `EtlWatermarkStore` |
| Embeddings | **`OnnxEmbeddingService`** (local ONNX + vocab) registered in **`Infrastructure.DependencyInjection`**; **`RagEmbeddingService`** (`/api/v1/embeddings`) exists as an alternative `IEmbeddingService` if you register it instead |

Keep **`embedding` column dimension** aligned with Financial RAG — for example **1024** in migrations matches `vector(1024)` on **`ticker_features`** — so ETL vectors stay comparable with RAG index settings.

---

## Pipelines overview

Five **independently scheduled** pipelines run in the API host. Each has a Quartz job and can be triggered manually via `POST /api/v1/pipeline/trigger/{name}`.

| Pipeline | Route segment `{name}` | Primary source(s) | Transform | Sink (PostgreSQL) |
|----------|------------------------|-------------------|-----------|-------------------|
| Market data | `market-data` | `MarketDataConnection` — `market_data.eod_bars` ∪ `market_data.market_quotes` | **`FeatureEngineer`** → embeddings from symbol text (today); placeholder columns for RSI/MACD/sentiment in row model | **`ticker_features`** |
| News | `news-data` | **Default:** HTTP **`NewsCrawler:ApiBaseUrl`** → `GET /api/v1/articles/changes` keyset pull (`NewsApiExtractor`). **Legacy:** DB `NewsCrawlerConnection` when **`NewsCrawler:UseDatabase=true`** | **`FeatureEngineer`** → embed title/summary + metadata-derived suffix; checkpoint `(crawled_at, id)` | **`ticker_features`** + **`etl_news_articles`** + RabbitMQ **`news.enriched.request`** |
| Fund balance | `fund-balance` | `FundBalanceConnection` → `FundBalanceDbProvider` / **`fund_balance.*`** | Validate + map to **`FundSnapshot`** | **`ai.fund_snapshots`** |
| Investor cohort | `investor-cohort` | Same `FundBalanceConnection` → **`InvestorCohortDbProvider`** | Aggregate positions/flows → **`InvestorCohortSnapshot`** | **`ai.investor_cohort_snapshots`** |
| Narrative docs | `narrative-docs` | **`DefaultConnection`** reads **`ai.fund_snapshots`** / **`ai.investor_cohort_snapshots`** (`FundNarrativeDbProvider`) | Deterministic text generation (**no LLM in ETL**) | **`ai.narrative_documents`** |

**Not wired today:** **`SentimentExtractor`** exists under `Extractors/` but there is **no registered pipeline job** consuming `RawSentimentData`; sentiment enrichment for news follows the **external** path over RabbitMQ.

---

## Detailed flow

### 1. Market data pipeline (`MarketDataPipeline`)

1. **Extract** — Streams rows from Postgres market DB (EOD bars plus latest quotes in one unioned query ordered by bar date descending).
2. **Transform** — For each **`RawMarketData`**, **`FeatureEngineer`** calls **`IEmbeddingService`** on **`input.Symbol`** and builds **`TickerFeature`** keyed by ticker + **`DateOnly`** from bar date.
3. **Load** — **`FeatureStoreLoader`** upserts into **`ticker_features`** `(ticker, date)` including **`embedding::vector`** and optional indicator fields **when populated** on the model.

Concurrency: parallelism **4** on transform, **2** on load (cancellation-aware).

---

### 2. News pipeline (`NewsDataPipeline`)

1. **Extract** — **Default:** **`NewsApiExtractor`** calls **`GET /api/v1/articles/changes`** on NewsCrawlerService with keyset params `after_crawled_at`, `after_id`, `limit` (no full-catalog scan, no COUNT). Watermark `{crawled_at:O}|{id:D}` in **`ai.etl_watermarks`** (`pipeline_name=news-data`, `provider_name=api`). **Legacy:** set **`NewsCrawler:UseDatabase=true`** to use **`NewsExtractor`** on **`NewsCrawlerConnection`**.
2. **Transform** — Builds **`TickerFeature`** from **`RawArticle`**; embedding text combines **title**, **summary**, and parsed **`metadata_json`** snippets (entities, themes, optional LLM sentiment field).
3. **Load** — Upserts **`ticker_features`** (primary ticker key = first ticker or **`UNKNOWN`**) **and** archives each **`RawArticle`** row into **`etl_news_articles`** for consumers that must not query the crawler database directly.
4. **Post-processing** —
   - Publishes one message per **`(ticker, date)`** to **`news.enriched.request`** listing **`article_ids`** for downstream sentiment/analysis workers.
   - Updates watermark to **`max(crawled_at, article_id)`** for incremental runs.

---

### 3. Fund balance pipeline (`FundBalancePipeline`)

1. **Extract** — **`FundBalanceSnapshotExtractor`** delegates to **`IFundBalanceProvider`** (implementation: **`FundBalanceDbProvider`** on **`fund_balance.fund_admin_summaries`**, flows, etc.).
2. **Transform** — Logic lives mainly in the provider + loader validation (canonical **`FundSnapshot`** with **`SourceRecordMetadata`**).
3. **Load** — **`FundSnapshotLoader`** inserts/updates **`ai.fund_snapshots`**. Invalid rows go to **`ai.etl_rejections`** via **`EtlRejectionLoader`**.

**Incremental mode** — Uses **`ai.etl_watermarks`** with **`pipeline_name` = `fund-balance`**, **`watermark_type` = `snapshot_date`** (default **`ProviderName` = `db`**). **`effectiveFromDate`** = **`fromDate`** query param **or** **last watermark + 1 day**; **`effectiveToDate`** defaults to **today UTC**.

---

### 4. Investor cohort pipeline (`InvestorCohortPipeline`)

1. **Extract** — **`InvestorCohortSnapshotExtractor`** → **`InvestorCohortDbProvider`** (same **`FundBalanceConnection`**, SQL over **`fund_admin_summaries`**, **`investor_certificate_positions`**, **`fund_flows`**).
2. **Load** — **`InvestorCohortSnapshotLoader`** → **`ai.investor_cohort_snapshots`** (with rejection path on validation failure).

Watermarks: **`pipeline_name` = `investor-cohort`**, same **`snapshot_date`** semantics as fund balance.

---

### 5. Narrative document pipeline (`NarrativeDocumentPipeline`)

1. **Extract** — **`NarrativeDocumentExtractor`** → **`FundNarrativeDbProvider`**, which reads **already materialized** **`ai.fund_snapshots`** and **`ai.investor_cohort_snapshots`** on **`DefaultConnection`** and composes **`NarrativeDocument`** records (deterministic commentary text for RAG-style retrieval).
2. **Load** — **`NarrativeDocumentLoader`** → **`ai.narrative_documents`** (`document_key`, body, optional **`summary_text`**, tags, effective dates, **`source_metadata`** JSON).

Watermarks: **`pipeline_name` = `narrative-docs`**. Date filtering uses **`effective_from`** when present, else **`Source.SourceTimestamp`**.

**Order of operations** — Run **fund-balance** and **investor-cohort** (or let their daily jobs run) **before** **narrative-docs** so source snapshot tables are populated.

---

## PostgreSQL feature store (created by migrator)

`dotnet run -- --migrate` (from **`ETLPipelineService.Api`**) ensures extensions (**`vector`**, **`pgcrypto`**), schema **`ai`**, and core tables:

| Object | Role |
|--------|------|
| **`etl_news_articles`** | Article archive mirrored from the news pipeline into **`SmartFund_ETL`** (titles, body, tickers, metadata) for **SentimentAnalysisService** and enrichment workers — **downstream services should read this (or Sentiment APIs), not `SmartFund_News` directly** |
| **`ticker_features`** | Ticker + date features, **`embedding vector(1024)`**, upsert on conflict |
| **`ai.fund_snapshots`** | Daily (or granular) fund KPIs for AI + narrative generation |
| **`ai.investor_cohort_snapshots`** | Cohort metrics per fund and date |
| **`ai.narrative_documents`** | Chatbot-ready narrative text linked to tenants/funds |
| **`ai.etl_watermarks`** | Pipeline / provider / tenant / fund scoped checkpoint values |
| **`ai.etl_rejections`** | Quarantined invalid rows with reason codes and payload JSON |

Optional **source** databases (`MarketDataConnection`, `FundBalanceConnection`, `NewsCrawlerConnection`) are **bootstrapped only when configured** and non-fatal if unreachable (logged).

---

## Quartz schedule (server local time)

| Job | Cron | Meaning |
|-----|------|---------|
| **MarketDataETLJob** | `0 0 * * * ?` | Every hour at **:00** |
| **NewsDataETLJob** | `0 30 * * * ?` | Every hour at **:30** |
| **FundBalanceETLJob** | `0 0 1 * * ?` | Daily **01:00** |
| **InvestorCohortETLJob** | `0 30 1 * * ?` | Daily **01:30** |
| **NarrativeDocumentETLJob** | `0 0 2 * * ?` | Daily **02:00** |

---

## Manual triggers and replay

Base URL (default bind): **`http://localhost:5202`**.

```powershell
# Market + news (names are lowercase with hyphen)
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/market-data"
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/news-data"
```

Fund-style pipelines accept optional **`fromDate`**, **`toDate`**, and **`useWatermark`** (default **`true`**; set **`false`** for full replays in the requested window):

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/fund-balance"
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/fund-balance?useWatermark=false&fromDate=2026-05-01&toDate=2026-05-14"
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/investor-cohort"
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/narrative-docs"
```

Manual runs return **202 Accepted** immediately; work executes in a **background task** (check logs for completion).

Development-only: `GET /api/v1/pipeline/debug/count` returns **`ticker_features`** row count (excluded from OpenAPI).

---

## How ETL data reaches the chatbot

[Financial RAG](../FinancialRAGService/README.md) can use **`ETL_DATABASE_URL`** to read **`ai.fund_snapshots`**, **`ai.investor_cohort_snapshots`**, and **`ai.narrative_documents`**, and merge that structured context with vector search over uploaded PDFs (see **Data stores and retrieval paths** in the Financial RAG README).

---

## Next step

For planned expansion (FUND, NAV, investor depth, richer chatbot context), see:

- [ETL Pipeline Improvement Plan](../../docs/ETL_PIPELINE_IMPROVEMENT_PLAN.md)

---

## Configuration

Edit **`appsettings.json`** (or environment-specific overrides):

- **`ConnectionStrings:DefaultConnection`** — Feature store / **`ai.*`** tables (ETL DB).
- **`ConnectionStrings:MarketDataConnection`** — Market bar + quote source.
- **`ConnectionStrings:FundBalanceConnection`** — Fund admin + investor position source for fund + cohort pipelines.
- **`ConnectionStrings:NewsCrawlerConnection`** — Used only when **`NewsCrawler:UseDatabase`** is `true`.
- **`ConnectionStrings:RabbitMQConnection`** — Bus for **`news.enriched.request`**.
- **`Redis:Configuration`** — Redis for shared infrastructure (as registered).
- **`EmbeddingSettings`** — Paths for ONNX model + vocab when using **`OnnxEmbeddingService`**.
- **`NewsCrawler:ApiBaseUrl`** — NewsCrawlerService base URL (default `http://localhost:8007`; Docker: `http://sfms-news-crawler-service:8007`).
- **`NewsCrawler:UseDatabase`** — When `true`, read crawler DB directly (legacy). Default `false` (API pull).
- **`NewsCrawler:PageSize`** — API page size for `/articles/changes` (max 200).
- **`NewsCrawler:MaxPagesPerRun`** — Cap pages per Quartz tick (`0` = unlimited backfill).
- **`PipelineSettings`** — Batch/parallelism hints (Dataflow blocks also set explicit degrees).
- **`ProviderSettings`** — Reserved for future multi-provider switching (`FundBalance` mode in config today).

### News ingest cutover (DB → API)

Switching from **`provider_name=db`** to **`api`** creates a separate watermark row. Safe options:

1. **Backfill** — leave API watermark empty; upserts in **`etl_news_articles`** and **`ticker_features`** dedupe on conflict.
2. **Fast cutover** — copy `watermark_value` in **`ai.etl_watermarks`** from `provider_name='db'` to `'api'` before the first API run to skip re-embedding unchanged articles.

---

## Verification checklist

- [ ] **Build**: `dotnet build` succeeds with no errors.
- [ ] **Migration**: `dotnet run -- --migrate` creates ETL tables, including **`ai.fund_snapshots`**, **`ai.investor_cohort_snapshots`**, **`ai.narrative_documents`**, **`ai.etl_watermarks`**, **`ai.etl_rejections`**.
- [ ] **Connectivity**: Logs show successful PostgreSQL (and RabbitMQ when news runs).
- [ ] **Manual run**: Triggers result in expected row counts in **`ticker_features`** and/or **`ai.*`**.
- [ ] **Scheduled run**: Logs after scheduled times show Quartz job execution.
- [ ] **Narrative run**: **`narrative-docs`** appends/updates **`ai.narrative_documents`** after snapshots exist.

---

## Project structure

| Project | Responsibility |
|---------|------------------|
| **Core** | Pipeline orchestration, interfaces, **`TickerFeature`** / job models, contracts (**`CanonicalModels`**, providers) |
| **Infrastructure** | Redis, ONNX embeddings, RabbitMQ bus, **`DatabaseMigrator`**, **`EtlWatermarkStore`**, DB providers (`FundBalance`, investor cohort, narrative) |
| **Extractors** | Source-specific readers (`MarketDataExtractor`, news extractors, thin extractors over providers) |
| **Transformers** | **`FeatureEngineer`**, **`TextCleaner`**, etc. |
| **Loaders** | **`FeatureStoreLoader`**, **`FundSnapshotLoader`**, cohort + narrative loaders, **`EtlRejectionLoader`**, **`CacheWarmer`** |
| **Api** | **`Program.cs`**, Quartz workers, health, pipeline HTTP surface |