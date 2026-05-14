# ETL Pipeline Improvement Plan

**Scope**: `ETLPipelineService`, `FinancialRAGService`, `SentimentAnalysisService`  
**Goal**: Expand the AI ingestion layer so the chatbot can answer questions about FUND, NAV, investor activity, market movement, and supporting documents with fresh, robust, and tenant-safe context.

---

## 1. Current State

The current ETL service is useful, but it is still optimized for a narrow feature set:

- It ingests market data and news data.
- It writes a single `ticker_features` record per ticker/date.
- It stores technical indicators plus sentiment and one embedding vector.
- It does not yet model fund-level NAV snapshots, investor cohorts, or chatbot-oriented narrative context.

Relevant files:

- [`Program.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Api/Program.cs)
- [`appsettings.json`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Api/appsettings.json)
- [`TickerFeature.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Core/Models/TickerFeature.cs)
- [`DatabaseMigrator.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Infrastructure/Services/DatabaseMigrator.cs)
- [`FinancialRAGService/app/main.py`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/FinancialRAGService/app/main.py)
- [`SentimentAnalysisService/app/main.py`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/SentimentAnalysisService/app/main.py)
- [`init-databases.sql`](C:/Users/Admin/source/repos/SmartFund/modules/InvestorManagement/infrastructure/scripts/init-databases.sql)

The source systems already exist in the repository:

- Investor profile data in `sfms_investor_profile`
- Fund balance and NAV data in `sfms_fund_balance`
- Trading/portfolio data in `sfms_trading`
- Market data in `sfms_market_data`
- News and sentiment pipelines in AI Intelligence services

---

## 2. Design Principles

1. Use a consumer-provider pattern for all upstream sources.
2. Keep the ETL service configuration-driven through env vars.
3. Separate raw landing data from normalized facts and published AI features.
4. Treat fund-level context as the primary chatbot unit.
5. Do not expose raw investor PII to the chatbot layer by default.
6. Make every ingestion step replayable, idempotent, and observable.
7. Keep local data as the source of truth for structured facts, and use RAG for narrative retrieval.

---

## 3. Target Data Products

### 3.1 Fund snapshots

Create one canonical record per fund per day, or per valuation cycle if NAV is intraday.

Suggested contents:

- NAV
- AUM / net assets
- daily return
- week-to-date and month-to-date return
- subscriptions and redemptions
- net fund flow
- cash ratio
- top holdings concentration
- portfolio drift
- realized and unrealized PnL
- risk flags

### 3.2 Investor-safe aggregates

Do not feed individual investor identities directly into chatbot context unless there is an explicit authorization path.

Suggested aggregates:

- investor count by segment or cohort
- active / inactive cohort counts
- subscription and redemption bands
- average ticket size
- retention and churn
- KYC / compliance status counts
- voting participation summary, if applicable
- anonymized exposure or activity summaries

### 3.3 Market and sentiment snapshots

Keep the current market/news path, but enrich it with higher-level context:

- daily ticker indicators
- aggregated sentiment by ticker and by fund
- news coverage counts
- topic labels
- source confidence
- recent catalysts and event tags

### 3.4 RAG-ready narrative artifacts

Generate text documents that can be embedded and retrieved by `FinancialRAGService`.

Examples:

- daily fund commentary
- NAV movement explanation
- investor flow summary
- portfolio change summary
- monthly fund fact sheet digest
- event timeline entry
- FAQ-style operational notes

---

## 4. Target Architecture

### 4.1 Extraction layer

Add a provider interface per domain:

- fund balance provider
- investor profile provider
- trading provider
- market data provider
- news provider
- sentiment provider
- document metadata provider

The provider implementation should be selected through env configuration. The ETL process should not know whether a source is REST, gRPC, direct DB, message queue, or another adapter.

### 4.2 Normalization layer

Convert source records into canonical domain models:

- `FundSnapshot`
- `NavSnapshot`
- `InvestorCohortSnapshot`
- `PortfolioSnapshot`
- `SentimentSnapshot`
- `NarrativeDocument`

Each record should include:

- source system
- source entity
- source timestamp
- processed timestamp
- correlation id
- tenant id
- fund id
- version or watermark

### 4.3 Feature generation layer

Split feature generation into separate transformers:

- market technical features
- fund risk and liquidity features
- investor behavior features
- sentiment features
- document embedding features

Avoid keeping all derived data in one tiny `ticker_features` table.

### 4.4 Loader layer

Use multiple loaders instead of a single feature-store sink:

- relational facts loader
- time-series snapshot loader
- vector/document loader
- dead-letter loader for rejected records
- audit log loader

### 4.5 Scheduler and orchestration

Keep Quartz for scheduled runs, but add:

- per-domain schedules
- manual backfill entrypoints
- date-range replay support
- incremental cursor checkpoints

---

## 5. Schema Strategy

### 5.1 Landing / raw tables

Store source-shaped rows with minimal transformation.

Purpose:

- backfills
- debugging
- replay
- data reconciliation

### 5.2 Canonical fact tables

Store normalized records with stable keys and deterministic upserts.

Recommended tables:

- `fund_daily_snapshots`
- `fund_nav_history`
- `fund_flow_history`
- `investor_cohort_snapshots`
- `portfolio_snapshots`
- `sentiment_snapshots`
- `ai_narrative_documents`
- `etl_rejections`
- `etl_watermarks`

### 5.3 Vector tables

Use a dedicated vector table for chatbot context chunks.

Recommended fields:

- entity type
- entity id
- fund id
- tenant id
- chunk text
- chunk hash
- embedding
- summary text
- source metadata
- valid from / valid to

### 5.4 Privacy controls

Introduce a clear boundary between:

- customer-facing chatbot context
- internal admin analytics
- raw operational data

For investor data, prefer cohort aggregates and role-based filters over raw person-level facts.

---

## 6. Pipeline Workstreams

### 6.1 Market and news refinement

Improve the existing pipelines by adding:

- better deduplication
- source freshness tracking
- late-arrival handling
- ticker normalization
- fund-to-ticker mapping support
- sentiment enrichment reuse from `SentimentAnalysisService`

### 6.2 Fund Balance pipeline

Add a dedicated extractor and transformer path for:

- NAV history
- balances
- subscriptions
- redemptions
- fees
- distributions
- portfolio valuation snapshots

This is the highest-priority new domain for chatbot usefulness.

### 6.3 Investor pipeline

Add a safe aggregate path for:

- profile counts
- segment summaries
- account status summaries
- compliance state
- voting participation, where relevant

Do not push raw identity fields into the chatbot index unless a separate secure use case requires it.

### 6.4 Trading pipeline

Pull portfolio structure and position changes into the AI layer:

- positions by asset class
- exposure changes
- rebalancing events
- concentration risk
- realized and unrealized profit or loss

### 6.5 RAG document pipeline

Generate and index documents from:

- fund factsheets
- monthly reports
- NAV commentaries
- policy documents
- board or committee notes
- disclosure files

Send the narrative output to `FinancialRAGService` for embedding and retrieval.

---

## 7. Chatbot-Specific Requirements

The chatbot should answer three kinds of questions:

1. Structured fact questions
2. Timeline and change questions
3. Narrative explanation questions

### 7.1 Structured facts

Examples:

- "What is the latest NAV?"
- "How much did the fund flow change this week?"
- "How many active investors does the fund have?"

Use the canonical fact tables for these answers.

### 7.2 Change questions

Examples:

- "Why did NAV drop yesterday?"
- "What changed in investor flows last week?"
- "Which holdings moved the most?"

Use a blend of snapshots, deltas, sentiment, and news.

### 7.3 Narrative questions

Examples:

- "Summarize the fund performance this month."
- "Explain the recent sentiment around the fund."
- "What are the key risks in the latest report?"

Use RAG documents and embeddings as the primary response path.

---

## 8. Consumer-Provider Configuration

Use env vars to select providers and modes.

Suggested pattern:

```env
ETL_PROVIDER_FUND_BALANCE=rest
ETL_PROVIDER_INVESTOR_PROFILE=rest
ETL_PROVIDER_TRADING=rest
ETL_PROVIDER_MARKET_DATA=db
ETL_PROVIDER_NEWS=db
ETL_PROVIDER_SENTIMENT=api
ETL_PIPELINE_MODE=incremental
ETL_ENABLE_VECTOR_OUTPUT=true
ETL_ENABLE_CHATBOT_ARTIFACTS=true
```

Recommended provider behavior:

- `db` for local replicated data
- `rest` for domain microservices
- `grpc` when a service exposes a stable contract
- `queue` when a service publishes events and the ETL consumes them

This should mirror the provider pattern already used in `SentimentAnalysisService`.

---

## 9. Data Quality and Reliability

Add these controls before expanding the data surface:

- schema validation on ingest
- idempotent upserts
- unique record hashes
- watermark checkpoints
- late-arrival reconciliation
- dead-letter capture
- null and range validation
- duplicate detection
- completeness checks
- freshness monitoring

Suggested hard checks:

- NAV cannot be null for published fund snapshots
- daily counts should reconcile against source totals
- embeddings must match the expected vector dimension
- source timestamps must not move backward without a replay marker

---

## 10. Observability

Expose metrics by domain:

- rows read
- rows written
- rows rejected
- batch duration
- source lag
- retry count
- dedup count
- vectorization latency
- backfill duration

Add logs with:

- request id
- batch id
- source system
- fund id
- tenant id
- watermark value

Add health/readiness checks that validate:

- source connectivity
- database connectivity
- vector store availability
- required provider config

---

## 11. Suggested Implementation Phases

### Phase 0 - Inventory and contract definition

Deliverables:

- canonical domain model definitions
- provider interface contracts
- source-to-target mapping document
- initial schema draft

Exit criteria:

- each upstream source has an owner and a contract
- chatbot-required fields are enumerated

### Phase 1 - Foundation hardening

Deliverables:

- extract raw / canonical / feature separation
- watermark persistence
- rejection table
- stronger migration logic
- ETL health and metrics

Exit criteria:

- a failed batch can be replayed safely
- source schema drift no longer breaks startup silently

### Phase 2 - Fund and NAV ingestion

Deliverables:

- fund balance connector
- NAV snapshot loader
- daily fund state table
- change detection / delta generation

Exit criteria:

- chatbot can answer latest NAV and fund flow questions from structured data

### Phase 3 - Investor-safe aggregations

Deliverables:

- cohort aggregation jobs
- compliance-safe summaries
- privacy filters
- tenant-scoped projections

Exit criteria:

- investor context can be used safely in chatbot responses without exposing PII

### Phase 4 - Narrative and vector artifacts

Deliverables:

- summary generator
- chatbot-ready chunks
- RAG loader integration
- source traceability in vector records

Exit criteria:

- `FinancialRAGService` can retrieve fund narratives generated from ETL outputs

### Phase 5 - Robustness and scale

Deliverables:

- parallelization tuning
- backfill scheduler
- dead-letter replay tools
- monitoring dashboards
- load testing

Exit criteria:

- large historical backfills complete without manual intervention
- scheduled runs remain stable under normal production volume

---

## 12. Concrete Next Sprint Backlog

1. Define canonical models for `FundSnapshot`, `NavSnapshot`, `InvestorCohortSnapshot`, and `NarrativeDocument`.
2. Add provider interfaces and env-driven provider selection.
3. Add a `fund_balance` extractor path and persistence tables.
4. Add watermark and rejection tables.
5. Generate daily fund narrative text and embed it into the RAG store.
6. Reuse sentiment outputs from `SentimentAnalysisService` instead of recalculating them inside ETL.
7. Add domain-level metrics and readiness checks.
8. Update `FinancialRAGService` to consume structured fund snapshots alongside document chunks.

Phase 0 scaffolding is now started in code and docs:

- canonical contracts: [`CanonicalModels.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Core/Contracts/Models/CanonicalModels.cs)
- provider interfaces: [`UpstreamProviders.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Core/Contracts/Providers/UpstreamProviders.cs)
- source mapping draft: [`ETL_SOURCE_TO_TARGET_MAPPING.md`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/docs/ETL_SOURCE_TO_TARGET_MAPPING.md)
- schema draft: [`ETL_SCHEMA_DRAFT.md`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/docs/ETL_SCHEMA_DRAFT.md)

Phase 1 foundation wiring has also started:

- `FundBalanceService` is now a concrete ETL provider through [`FundBalanceDbProvider.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Infrastructure/Providers/FundBalanceDbProvider.cs)
- canonical fund snapshots are extracted by [`FundBalanceSnapshotExtractor.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Extractors/FundBalanceSnapshotExtractor.cs)
- fund snapshots are loaded into `ai.fund_snapshots` by [`FundSnapshotLoader.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Loaders/FundSnapshotLoader.cs)
- the pipeline is available through [`FundBalancePipeline.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Core/Pipeline/FundBalancePipeline.cs)
- investor-safe cohort snapshots are now extracted by [`InvestorCohortDbProvider.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Infrastructure/Providers/InvestorCohortDbProvider.cs)
- cohort snapshots are persisted into `ai.investor_cohort_snapshots` by [`InvestorCohortSnapshotLoader.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Loaders/InvestorCohortSnapshotLoader.cs)
- the cohort pipeline is available through [`InvestorCohortPipeline.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Core/Pipeline/InvestorCohortPipeline.cs)
- invalid fund and cohort rows are quarantined into `ai.etl_rejections` through [`EtlRejectionLoader.cs`](C:/Users/Admin/source/repos/SmartFund/modules/AIIntelligence/services/ETLPipelineService/src/ETLPipelineService.Loaders/EtlRejectionLoader.cs)

---

## 13. Success Criteria

The ETL improvement is successful when:

- chatbot answers about FUND, NAV, and investor activity are backed by fresh structured data
- the same question can be replayed from historical state
- fund summaries are explainable and source traceable
- investor PII remains protected
- pipeline failures are isolated to one domain and can be replayed
- vector outputs are deterministic enough for stable retrieval
