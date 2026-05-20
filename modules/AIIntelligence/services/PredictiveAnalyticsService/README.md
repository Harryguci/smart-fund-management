# PredictiveAnalyticsService

**Predictive Analytics & Forecasting Service for SmartFund Management System**

## Overview

The PredictiveAnalyticsService is the core intelligence engine of the SmartFund platform. It provides sophisticated financial forecasting by combining technical indicators, market flows, and news sentiment using state-of-the-art Large Language Models (LLMs) and traditional statistical methods. The service generates both numerical predictions (price targets, confidence intervals) and narrative-driven investment insights.

## Features

✅ **Multi-Modal Price Forecasting**: Combines price history, volume, and sentiment features for robust predictions.  
✅ **AI-Driven Narratives**: Leverages Gemini or OpenAI models to generate human-readable analysis reports and "The Narrative" behind price movements.  
✅ **Market Flows Analysis**: Analyzes fund balances and capital flows to detect institutional and retail trends.  
✅ **Real-Time Recalibration**: Uses Redis to cache and update predictions dynamically as new market data arrives.  
✅ **Scheduled Forecasts**: Automatically runs background forecasting tasks at configurable intervals.  
✅ **Cross-Service Synthesis**: Integrates data from `MarketDataService`, `SentimentAnalysisService`, and `FundBalanceService`.

**News and sentiment**: Recent headlines and aggregated sentiment are loaded via the **SentimentAnalysisService** API (`SENTIMENT_ANALYSIS_SERVICE_URL`). This service does **not** connect to **NewsCrawlerService**; upstream news is materialized by **ETLPipelineService** into `SmartFund_ETL` (and/or retrieved via configured third-party news APIs inside SentimentAnalysisService).

## Technology Stack

- **Core**: Python 3.11+, FastAPI
- **AI Models**: Google Gemini (1.5 Flash), OpenAI (GPT-4o)
- **Database**: PostgreSQL (Feature Store) via SQLAlchemy + Asyncpg
- **Caching**: Redis (Real-time recalibration and state)
- **Messaging**: RabbitMQ (Event publishing for forecast updates)
- **Data Processing**: NumPy, Pandas, Scikit-learn

## Project Structure

```
PredictiveAnalyticsService/
├── app/
│   ├── api/v1/          # API endpoints (flows, price, analysis)
│   ├── core/            # Configuration and security settings
│   ├── db/              # Database session, models, and migrations
│   ├── integrations/    # External service clients (Redis, LLMs, SFMS services)
│   ├── schemas/         # Pydantic validation schemas
│   ├── services/        # Core business logic (forecasting, analytics)
│   └── main.py          # Application entry point
├── pyproject.toml       # Poetry dependency management
├── .env.example         # Environment template
└── README.md            # This file
```

## Quick Start

### Prerequisites

- Python 3.11+
- PostgreSQL, Redis, RabbitMQ
- LLM API Keys (Gemini or OpenAI)

### Installation

```bash
# Navigate to service
cd modules/AIIntelligence/services/PredictiveAnalyticsService

# Install dependencies
poetry install

# Setup environment
cp .env.example .env
# Configure your DBs and LLM API keys in .env
```

### Running the Service

```bash
# Start the FastAPI server
python -m app.main
```

The service runs background forecasting tasks automatically upon startup.

## API Documentation

### Key Endpoints

#### `GET /api/v1/price/forecast/{ticker}`
Get the latest numerical price forecast for a symbol, including confidence intervals.

#### `GET /api/v1/analysis/narrative/{ticker}`
Generate an AI-driven "Narrative" report explaining the current market sentiment and price outlook.

#### `GET /api/v1/flows/market-summary`
Analyze recent market-wide flows and capital movements.

Full documentation is available via **Swagger UI** at `/docs`.

## Configuration

Key environment variables:

| Variable | Description | Default |
|----------|-------------|---------|
| `FEATURE_STORE_DATABASE_URL` | PostgreSQL Feature Store connection | `None` |
| `REDIS_URL` | Redis connection for real-time data | `None` |
| `LLM_PROVIDER` | `gemini`, `openai`, or `fingpt` | `gemini` |
| `GEMINI_API_KEY` | Google AI API Key | `None` |
| `FINGPT_LLM_BASE_URL` | OpenAI-compatible FinGPT endpoint | `None` |
| `FINGPT_LLM_MODEL` | FinGPT model id | `FinGPT-forecast` |
| `SENTIMENT_ANALYSIS_SERVICE_URL` | URL of the sentiment microservice | `http://localhost:8000/api/v1` |

## Background Tasks

The service initializes a `run_scheduled_forecasts` task on startup. This task periodically:
1. Pulls the latest technical indicators from the Feature Store.
2. Fetches aggregated sentiment scores.
3. Triggers the forecasting models.
4. Publishes `prediction.forecast_updated` events via RabbitMQ.

---

**Version**: 1.0.0  
**Status**: ✅ Core Intelligence Operational  
**Last Updated**: May 02, 2026
