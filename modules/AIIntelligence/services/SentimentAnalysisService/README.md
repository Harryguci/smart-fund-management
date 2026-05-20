# SentimentAnalysisService

**Sentiment Analysis Service for SmartFund Management System - AI Intelligence Module**

## Overview

The SentimentAnalysisService is a high-performance microservice designed to quantify market sentiment from financial news and data. It defaults to **FinBERT**, and can also switch to **FinGPT** checkpoints for finance-specific sentiment analysis when configured. The service provides both real-time synchronous analysis and asynchronous background processing capabilities. It integrates seamlessly with the SmartFund ETL pipeline to enrich market data with high-dimensional sentiment features.

## Features

✅ **FinBERT Intelligence**: Industry-leading sentiment classification (Bullish/Bearish/Neutral) with high confidence scoring.  
✅ **Synchronous REST API**: Fast endpoints for single text and batch sentiment analysis.  
✅ **Ticker-Specific Aggregation**: Automatically fetch news for specific tickers and compute volume-weighted sentiment scores.  
✅ **Historical Time-Series**: Retrieve aggregated sentiment history (daily/hourly) for technical analysis and forecasting.  
✅ **Background Enrichment**: Integrated RabbitMQ consumers for processing large-scale news streams asynchronously.  
✅ **Multi-Source Integration**: Default in-stack news from **ETL** (`SmartFund_ETL.etl_news_articles`, populated by `ETLPipelineService` news pipeline) plus optional **ProviderSystem**, **Alpha Vantage**, and **NewsAPI** — not directly from **NewsCrawlerService**.  
✅ **Multi-Tenancy**: Built-in support for tenant isolation across database, cache, and messaging layers.  
✅ **Performance Optimized**: Model pre-loading, asynchronous processing, and Redis caching.

## Technology Stack

- **Core**: Python 3.11+, FastAPI
- **ML Engine**: FinBERT by default, optional FinGPT (Transformers + PyTorch)
- **Database**: PostgreSQL (SQLAlchemy + Asyncpg)
- **Messaging**: RabbitMQ (Aio-pika)
- **Caching**: Redis
- **Task Queue**: Celery (Optional background scheduling)
- **Validation**: Pydantic v2

## Project Structure

```
SentimentAnalysisService/
├── app/
│   ├── api/v1/          # API endpoints (sentiment, jobs)
│   ├── core/            # Configuration and security settings
│   ├── db/              # Database session and repositories
│   ├── integrations/    # External API clients (Alpha Vantage, etc.)
│   ├── ml/              # FinBERT model management and inference logic
│   ├── models/          # SQLAlchemy ORM models
│   ├── schemas/         # Pydantic validation schemas
│   ├── services/        # Business logic and news providers
│   ├── utils/           # Utility functions (caching, formatting)
│   ├── workers/         # RabbitMQ consumers and Celery tasks
│   └── main.py          # Application entry point
├── tests/               # Unit and integration test suite
├── Dockerfile           # Production container definition
├── pyproject.toml       # Poetry dependency management
├── .env.example         # Environment template
└── README.md            # This file
```

## Quick Start

### Prerequisites

- Python 3.11+
- PostgreSQL, Redis, RabbitMQ
- Poetry

### Installation

```bash
# Clone and navigate to service
cd modules/AIIntelligence/services/SentimentAnalysisService

# Install dependencies
poetry install

# Setup environment
cp .env.example .env
# Edit .env with your database and API credentials
```

### Running the Service

```bash
# Run API server
python -m app.main

# Run Background Worker (RabbitMQ Enrichment)
python -m app.workers.enrichment_worker
```

## API Documentation

### Key Endpoints

#### `POST /api/v1/sentiment/analyze-text`
Analyze sentiment for a single block of text.

#### `POST /api/v1/sentiment/batch`
Analyze multiple texts in a single request for higher throughput.

#### `GET /api/v1/sentiment/ticker/{ticker}`
Get the latest aggregated sentiment for a specific stock ticker. Supports lookback window and provider override.

#### `GET /api/v1/sentiment/history/{ticker}`
Fetch time-series sentiment data for visualization in price charts. Supports `hourly` and `daily` granularity.

#### `GET /api/v1/jobs/{job_id}`
Monitor the status of asynchronous analysis jobs.

Full documentation is available via **Swagger UI** at `/docs` when the service is running.

## Configuration

The service is configured via environment variables. Key settings include:

| Variable | Description | Default |
|----------|-------------|---------|
| `DATABASE_URL` | Main application database | `None` |
| `FEATURE_STORE_DATABASE_URL` | Connection to SFMS ETL Feature Store | `None` |
| `RABBITMQ_URL` | Message broker connection string | `None` |
| `REDIS_URL` | Cache and session storage | `None` |
| `MODEL_DEVICE` | `cpu` or `cuda` for model inference | `cpu` |
| `ALPHA_VANTAGE_API_KEY` | API key for Alpha Vantage news | `None` |

## Background Processing

The service uses RabbitMQ for high-throughput sentiment enrichment. When the ETL pipeline crawls new articles, it publishes messages to the `sentiment.enrichment.requests` queue. The `enrichment_worker` consumes these, performs inference using the configured sentiment model, and persists the results to the feature store for downstream forecasting services.

## Multi-Tenancy

Designed for enterprise scale, the service supports the `X-Tenant-Id` header. When enabled, it provides:
- **Database Isolation**: Tenant-specific data filtering or schema separation.
- **Cache Isolation**: Tenant-prefixed keys in Redis.
- **Messaging Isolation**: Tenant-aware routing keys in RabbitMQ.

---

**Version**: 1.1.0  
**Status**: ✅ Production Ready  
**Last Updated**: May 02, 2026
