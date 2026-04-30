# ETL Pipeline Service (.NET 10)

This service is the core data processing engine for the SmartFund platform. It extracts raw data from multiple microservices (News, Market Data, Sentiment), transforms it into unified features (including vector embeddings), and loads it into the Feature Store for AI consumption.

## 🏗️ Architecture

- **Engine**: .NET 10 Minimal API
- **Pipeline**: TPL Dataflow (DAG-based processing)
- **Data Access**: Dapper + Npgsql
- **Embeddings**: 
  - **MVP**: Option C (FinancialRAG API)
  - **Production**: Option A (Local ONNX Runtime with BGE-large)
- **Scheduling**: Quartz.NET

## 📋 Prerequisites

1. **.NET 10 SDK** installed.
2. **PostgreSQL** running with the following databases:
   - `SmartFund_NewsCrawler`
   - `SmartFund_MarketData`
   - `SmartFund_Sentiment`
   - `SmartFund_ETL` (Target Feature Store)
3. **Redis** for cache warming.
4. **FinancialRAGService** running (if using Option C for embeddings).

## 🚀 Setup & Execution

### 1. Configuration
Update `src/ETLPipelineService.Api/appsettings.json` with your connection strings:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Database=SmartFund_ETL;...",
  "MarketDataConnection": "Host=localhost;Database=SmartFund_MarketData;...",
  "NewsCrawlerConnection": "Host=localhost;Database=SmartFund_NewsCrawler;..."
}
```

### 2. (Optional) ONNX Model Setup for Option A
To use local embeddings, download the BGE-large model:
1. Download `model.onnx` and `vocab.txt` from [Qdrant/bge-large-en-v1.5-onnx](https://huggingface.co/Qdrant/bge-large-en-v1.5-onnx).
2. Place them in: `src/ETLPipelineService.Infrastructure/MLModels/`.

### 3. Run the Service
```bash
cd src/ETLPipelineService.Api
dotnet run
```
The API will be available at `http://localhost:5202` (check your console for actual port).

## ✅ Verification Checklist

Use the following checklist to ensure the service is running correctly:

- [ ] **Health Check**: `GET /health` returns `{ "status": "Healthy" }`.
- [ ] **Swagger UI**: Access `http://localhost:5202/swagger` to view endpoints.
- [ ] **Database Connection**: Verify logs for "Starting extraction" when a pipeline is triggered.
- [ ] **Pipeline Execution**: 
    - [ ] Trigger via `POST /api/v1/pipeline/trigger/MarketData`.
    - [ ] Check `SmartFund_ETL` database for new rows in `ticker_features`.
- [ ] **Redis Warming**: Verify keys `features:<TICKER>` exist in Redis after a run.
- [ ] **Scheduling**: Verify in logs that `ETLPipelineJob` triggers every hour.

## 🛠️ Troubleshooting

- **ModelNotFound**: Ensure `.onnx` files are in the `MLModels` folder and set to "Copy if Newer" in the `.csproj`.
- **RAG Connection**: If using Option C, ensure `FinancialRAGService` is reachable at the configured URL.
- **DB Permission**: Ensure the ETL service user has `SELECT` permissions on the source databases and `INSERT/UPDATE` on the feature store.
