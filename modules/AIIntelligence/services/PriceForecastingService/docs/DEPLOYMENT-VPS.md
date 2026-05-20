# Independent VPS deployment (Price Forecasting)

This document evaluates running **PriceForecastingService** on its **own Linux VPS**, separate from—or partially overlapping with—the broader SmartFund Docker stack (`sfms-network`).

## Verdict

**Partially yes.** The API is **deployable on a dedicated VPS** using [`Dockerfile`](../Dockerfile) (Python 3.11, Poetry, uvicorn). However:

- **[`docker-compose.yml`](../docker-compose.yml)** is **not** a self-contained VPS stack out of the box (see below).
- **Endpoints differ in requirements**: some need Postgres plus **Market Data**; others need a **second database** (`SmartFund_ETL` / `ticker_features`) and/or **Financial RAG**.

Treat “independent VPS” as: *this machine hosts the forecasting API plus whichever backing services you run locally or point to by URL*—not necessarily “zero other SmartFund components.”

---

## What blocks drop-in standalone today

### 1. Compose assumes the SmartFund Docker network

[`docker-compose.yml`](../docker-compose.yml) attaches to an **external** network `sfms-network` and sets environment URLs to internal hostnames (`sfms-postgres`, `sfms-redis`, `sfms-sentiment-api`, `sfms-market-data-service`, `sfms-financial-rag-service`). There are **no** Postgres, Redis, or RabbitMQ **services** defined in this compose file.

On a fresh VPS, `docker compose up` **does not** create that infrastructure unless another stack already defined `sfms-network` and those containers.

### 2. README vs compose mismatch

[`README.md`](../README.md) describes starting “API, PostgreSQL, Redis” via compose and mentions `docker-compose up -d postgres redis`, but the service compose **only** defines `price-forecasting-service`. Those instructions assume a **parent** compose stack or manual infra.

### 3. Two PostgreSQL URLs

[`app/core/config.py`](../app/core/config.py) defines:

- **`DATABASE_URL`** — primary application database (tables created on startup in [`app/main.py`](../app/main.py)).
- **`ETL_DATABASE_URL`** — defaults to database **`SmartFund_ETL`**.

[`app/db/session.py`](../app/db/session.py) creates two async engines. The ETL session is used by [`get_transformer_service`](../app/api/dependencies.py), which reads [`ticker_features`](../app/db/repositories/feature_store.py).

| Route | Database expectation |
|-------|----------------------|
| `POST /api/v1/forecast/price` | **`DATABASE_URL`** for persistence; ensemble path does not require ETL until transformer routes are used |
| `POST /api/v1/forecast/transformer` | **`ETL_DATABASE_URL`** must expose **`ticker_features`** populated (typically via ETL pipeline) |

---

## External HTTP dependencies (by feature)

```mermaid
flowchart LR
  subgraph api [PriceForecasting_API]
    UC1[forecast_price]
    UCtrans[forecast_transformer]
    UCval[valuation]
    UCstress[stress-test]
    UCrec[recommendations]
  end
  subgraph deps [Reachable_services]
    MD[MarketDataService]
    Sent[SentimentAnalysisService]
    RAG[FinancialRAGService]
    PG1[(Postgres_app_DB)]
    PG2[(Postgres_ETL_DB)]
    Redis[(Redis)]
  end
  UC1 --> MD
  UC1 --> Sent
  UC1 --> PG1
  UCtrans --> PG1
  UCtrans --> PG2
  UCval --> MD
  UCval --> RAG
  UCstress --> MD
  UCstress --> RAG
  UCrec --> Sent
  UCrec --> MD
  UCrec --> RAG
  UCrec -.-> Redis
```

| Dependency | Required for | Notes |
|------------|--------------|--------|
| **Market Data** (`MARKET_DATA_SERVICE_URL`) | OHLCV and related flows via [`MarketDataClient`](../app/integrations/market_data_client.py); valuation / backtest / stress | Hard for **real** forecast data; [`forecast_price`](../app/api/v1/endpoints/forecast.py) can fall back after errors |
| **Sentiment** (`SENTIMENT_SERVICE_URL`) | Sentiment-augmented forecasting / recommendations | [`ForecastService`](../app/services/forecast_service.py) degrades gracefully if sentiment fails |
| **RAG** (`RAG_SERVICE_URL`) | Fair value, stress tests, batch recommendation orchestration | [`ValuationService`](../app/services/valuation_service.py), [`StressTestService`](../app/services/stress_test_service.py), [`recommendation_batch_service`](../app/services/recommendation_batch_service.py) |
| **Redis / Celery** | Async recommendation flows ([`app/workers`](../app/workers), [`recommendations`](../app/api/v1/endpoints/recommendations.py)) | Broker/backend default to `REDIS_URL`; run a **Celery worker** on the VPS if you use those APIs |
| **RabbitMQ** (`RABBITMQ_URL`) | Optional events | [`rabbitmq.py`](../app/integrations/rabbitmq.py) only when publishing is used |

---

## Resource and operations notes

- **CPU / RAM**: Startup initializes [`EnsembleForecaster`](../app/ml/ensemble_forecaster.py) in [`main.py`](../app/main.py) lifespan. Dependencies use **CPU** PyTorch wheels ([`pyproject.toml`](../pyproject.toml)). Allow overhead for **first-boot Hugging Face downloads** (`FINBERT_MODEL_NAME`, etc.).
- **`VLLM_ENABLED`**: Optional GPU-heavy path—**off** by default; typical VPS deployments assume CPU unless you provision GPU.

---

## Capability matrix (independent VPS)

| Goal | Feasible on VPS? |
|------|------------------|
| Container up + `GET /health` | Yes — minimal configuration |
| `POST /api/v1/forecast/price` with **real** history | Yes — if **Postgres** + **Market Data** API are reachable |
| `POST /api/v1/forecast/transformer` | Yes — if **ETL DB** exists with **`ticker_features`** schema and data |
| Valuation / stress / full recommendations | Yes — if **RAG** (+ Market Data, ± Sentiment, ± Redis/worker) |

There is **no** [`docker-compose.standalone.yml`](../docker-compose.yml) in this service yet (contrast [FinancialRAGService standalone compose](../../FinancialRAGService/docker-compose.standalone.yml)). For single-VPS bring-up, either mirror that pattern or run this container with `.env` URLs pointing at Postgres/Redis and sibling APIs on the same host or elsewhere.

---

## Suggested next steps (repository maintenance)

- Add **standalone compose** (bundled Postgres/Redis optional profiles) **or** document external URLs explicitly.
- **Align README** compose instructions with the actual [`docker-compose.yml`](../docker-compose.yml) contents.
- Document a **minimum env matrix** per endpoint family for operators.
