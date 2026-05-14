# ETL Pipeline Service (.NET 10)

This service is the core data processing engine for the SmartFund platform. It extracts raw data from multiple microservices (News, Market Data, Sentiment), transforms it into unified features (including vector embeddings), and loads it into the Feature Store for AI consumption.

## 🏗️ Architecture

- **Engine**: .NET 10 Minimal API
- **Pipeline**: TPL Dataflow (DAG-based processing)
- **Data Access**: Dapper + Npgsql
- **Embeddings**: 
  - **MVP**: Option C (FinancialRAG API)
  - **Production**: Option A (Local ONNX Runtime with BGE-Large)
- **Scheduling**: Quartz.NET (Hourly execution)

## 🚀 Getting Started

### 1. Database Migration
The service includes a self-bootstrapping "Migration Mode" that creates the necessary databases and tables (including pgvector extensions).

Run the following command from the `src/ETLPipelineService.Api` directory:

```powershell
dotnet run -- --migrate
```

### 2. Running the Service
To start the API and the background scheduler:

```powershell
dotnet run
```

The service will be available at `http://localhost:5202`.

### 3. Manual Trigger (Testing)
You can manually trigger a pipeline execution without waiting for the hourly schedule:

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/MarketData"
```

You can also trigger fund snapshot ingestion once `FundBalanceConnection` is configured:

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/fund-balance"
```

Replay support:

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/fund-balance?useWatermark=false&fromDate=2026-05-01&toDate=2026-05-14"
```

Investor-safe cohort snapshots are available too:

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/investor-cohort"
```

Deterministic narrative documents can also be generated from the fund snapshots:

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:5202/api/v1/pipeline/trigger/narrative-docs"
```

## Next Step

For the planned expansion into FUND, NAV, investor, and chatbot-ready context, see:

- [ETL Pipeline Improvement Plan](../../docs/ETL_PIPELINE_IMPROVEMENT_PLAN.md)

## 🛠️ Configuration

Edit `appsettings.json` to configure:
- **ConnectionStrings**: Credentials for Source and Feature Store databases.
- **EmbeddingSettings**: URL for the RAG API or path to ONNX models.
- **PipelineSettings**: Batch sizes and parallelism levels.
- **ProviderSettings**: Domain provider mode selection for future source switching.

## ✅ Verification Checklist

- [ ] **Build**: `dotnet build` succeeds with no errors.
- [ ] **Migration**: `dotnet run -- --migrate` successfully creates the ETL tables, including `ai.fund_snapshots`, `ai.investor_cohort_snapshots`, and `ai.narrative_documents`.
- [ ] **Connectivity**: Service logs show successful connection to Redis and PostgreSQL.
- [ ] **Manual Run**: Triggering the API results in processed features appearing in the `SmartFund_ETL` database.
- [ ] **Scheduled Run**: Check logs after the top of the hour to verify Quartz execution.
- [ ] **Narrative Run**: Triggering `narrative-docs` writes daily commentary into `ai.narrative_documents`.

## 📦 Project Structure

- **Core**: Interfaces, Models, and Pipeline Orchestration.
- **Infrastructure**: Implementation of external services (Redis, ONNX, RAG).
- **Extractors**: Database-specific extraction logic.
- **Transformers**: Feature engineering and embedding generation.
- **Loaders**: Data persistence to Feature Store.
