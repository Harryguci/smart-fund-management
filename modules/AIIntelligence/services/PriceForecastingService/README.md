# Price Forecasting Service

**SmartFund Management System - AI Intelligence Module**  
**Status**: 🟢 Active Development  
**Version**: 1.0.0

---

## Overview

The **Price Forecasting Service** provides AI-powered price prediction and investment analysis for the SmartFund Management System. It combines multiple ML models (LSTM, Prophet, Technical Analysis) with sentiment analysis and fundamental data to generate comprehensive investment recommendations.

### Key Features

1. **Price Forecasting (UC1)**: Predict future price movements using ensemble ML models
2. **Fair Value Analysis (UC2)**: Calculate intrinsic value using DCF, P/E, P/B methods
3. **Sentiment-Adjusted Forecasting (UC3)**: Integrate market sentiment into predictions
4. **Trade Recommendations (UC4)**: Generate BUY/SELL/HOLD recommendations
5. **Portfolio Stress Testing (UC5)**: Simulate market scenarios and assess risk

**News and sentiment**: This service does **not** read **NewsCrawlerService**. Sentiment (and any news snippets used for narratives) is obtained via the **SentimentAnalysisService** HTTP API (`SENTIMENT_SERVICE_URL`), which in turn uses **ETL** materialized news tables and/or third-party news APIs.

### Technology Stack

| Component         | Technology                     | Purpose                               |
| ----------------- | ------------------------------ | ------------------------------------- |
| **Framework**     | Python 3.11, FastAPI           | REST API                              |
| **ML/AI**         | PyTorch, Transformers, Prophet | Price forecasting, sentiment analysis |
| **Database**      | PostgreSQL 16                  | Store forecasts and analysis results  |
| **Cache**         | Redis                          | Performance optimization              |
| **Message Queue** | RabbitMQ                       | Event-driven communication            |
| **Container**     | Docker                         | Deployment                            |

---

## Quick Start

### Prerequisites

- Python 3.11+
- Docker and Docker Compose
- Poetry (for local development)

### Running with Docker Compose

```bash
# Navigate to service directory
cd modules/AIIntelligence/services/PriceForecastingService

# Start all services (API, PostgreSQL, Redis)
docker-compose up -d

# Check service status
docker-compose ps

# View logs
docker-compose logs -f price-forecasting-service
```

The service will be available at `http://localhost:8005`.

### Local Development

```bash
# Install Poetry
pip install poetry

# Install dependencies
poetry install

# Copy environment file
cp .env.example .env

# Start infrastructure (PostgreSQL, Redis)
docker-compose up -d postgres redis

# Run the service
poetry run uvicorn app.main:app --reload --port 8005
```

---

## API Documentation

Once running, access the interactive API documentation at:

- Swagger UI: `http://localhost:8005/docs`
- ReDoc: `http://localhost:8005/redoc`

### Key Endpoints

#### Price Forecasting

```http
POST /api/v1/forecast/price
{
  "symbol": "AAPL",
  "horizon_days": 30,
  "include_confidence": true
}
```

#### Fair Value Analysis

```http
POST /api/v1/valuation/fair-value
{
  "symbol": "AAPL",
  "methods": ["dcf", "pe", "pb"]
}
```

#### Trade Recommendations

```http
GET /api/v1/recommendations/AAPL
```

#### Portfolio Stress Test

```http
POST /api/v1/stress-test/portfolio
{
  "portfolio": {"AAPL": 0.3, "MSFT": 0.2, "GOOGL": 0.5},
  "scenario": "market_crash",
  "horizon_days": 30
}
```

---

## Architecture

### Service Structure

```
PriceForecastingService/
├── app/
│   ├── __init__.py
│   ├── main.py                 # FastAPI application entry
│   ├── config.py               # Configuration management
│   │
│   ├── api/v1/                 # API layer
│   │   ├── router.py           # API router registration
│   │   └── endpoints/          # API endpoints
│   │       ├── forecast.py     # UC1: Price forecasting
│   │       ├── valuation.py    # UC2: Fair value analysis
│   │       ├── recommendations.py  # UC4: Trade recommendations
│   │       └── stress_test.py  # UC5: Portfolio stress testing
│   │
│   ├── core/                   # Core configuration
│   │   └── config.py           # Settings & environment
│   │
│   ├── db/                     # Database layer
│   │   ├── session.py          # DB connection
│   │   └── models/             # SQLAlchemy models
│   │       ├── price_forecast.py
│   │       ├── fair_value_analysis.py
│   │       └── ai_recommendation.py
│   │
│   ├── ml/                     # Machine Learning models
│   │   ├── price_lstm.py       # LSTM for price forecasting
│   │   └── finbert_model.py    # FinBERT for sentiment analysis
│   │
│   ├── integrations/           # External service clients
│   │   ├── market_data_client.py   # MarketDataService integration
│   │   ├── sentiment_client.py     # SentimentAnalysisService integration
│   │   └── rag_client.py           # FinancialRAGService integration
│   │
│   └── schemas/                # Pydantic models (DTOs)
│       └── forecast.py         # Request/response schemas
│
├── tests/                      # Unit and integration tests
├── .env.example                # Environment variables template
├── docker-compose.yml          # Docker Compose configuration
├── Dockerfile                  # Docker image definition
├── pyproject.toml              # Python dependencies
└── README.md                   # This file
```

### Integration with SFMS

The Price Forecasting Service integrates with other SFMS services:

```
┌───────────────────────────────────────────────────────────────────┐
│                    Price Forecasting Service                      │
├───────────────────────────────────────────────────────────────────┤
│                                                                   │
│  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────────┐ │
│  │  Market Data     │  │  Sentiment       │  │  Financial RAG   │ │
│  │  Service         │  │  Analysis        │  │  Service         │ │
│  │                  │  │  Service         │  │                  │ │
│  │  - Real-time     │  │  - Bullish/      │  │  - Financial     │ │
│  │    prices        │  │    Bearish       │  │    metrics       │ │
│  │  - Historical    │  │    sentiment     │  │  - DCF inputs    │ │
│  │    data          │  │                  │  │                  │ │
│  └──────────────────┘  └──────────────────┘  └──────────────────┘ │
│           │                     │                     │           │
│           └─────────────────────┴─────────────────────┘           │
│                                 │                                 │
│                                 ▼                                 │
│                    ┌──────────────────────┐                       │
│                    │  Price Forecasting   │                       │
│                    │  Service             │                       │
│                    │                      │                       │
│                    │  - LSTM Model        │                       │
│                    │  - Prophet Model     │                       │
│                    │  - Ensemble          │                       │
│                    │  - Recommendation    │                       │
│                    │    Engine            │                       │
│                    └──────────────────────┘                       │
│                                │                                  │
│                                ▼                                  │
│                    ┌──────────────────────┐                       │
│                    │  PostgreSQL          │                       │
│                    │  - Forecasts         │                       │
│                    │  - Valuations        │                       │
│                    │  - Recommendations   │                       │
│                    └──────────────────────┘                       │
│                                                                   │
└───────────────────────────────────────────────────────────────────┘
```

---

## Configuration

### Environment Variables

| Variable                  | Description                    | Default                     |
| ------------------------- | ------------------------------ | --------------------------- |
| `APP_NAME`                | Service name                   | "Price Forecasting Service" |
| `APP_VERSION`             | Service version                | "1.0.0"                     |
| `DEBUG`                   | Debug mode                     | false                       |
| `PORT`                    | Service port                   | 8005                        |
| `DATABASE_URL`            | PostgreSQL connection string   | -                           |
| `REDIS_URL`               | Redis connection string        | -                           |
| `SENTIMENT_SERVICE_URL`   | Sentiment Analysis Service URL | http://localhost:8000       |
| `MARKET_DATA_SERVICE_URL` | Market Data Service URL        | http://localhost:8001       |
| `RAG_SERVICE_URL`         | Financial RAG Service URL      | http://localhost:8002       |

See `.env.example` for all available options.

---

## Development

### Running Tests

```bash
# Run all tests
poetry run pytest

# Run with coverage
poetry run pytest --cov=app --cov-report=html

# Run specific test file
poetry run pytest tests/unit/test_forecast.py -v
```

### Code Formatting

```bash
# Format code with Black
poetry run black app/

# Sort imports with isort
poetry run isort app/

# Lint with Flake8
poetry run flake8 app/

# Type checking with mypy
poetry run mypy app/
```

---

## Deployment

### VPS / standalone topology

For whether this service can run without the full SmartFund Docker stack, required backing services, and compose caveats, see **[docs/DEPLOYMENT-VPS.md](docs/DEPLOYMENT-VPS.md)**.

### Docker

```bash
# Build Docker image
docker build -t price-forecasting-service:1.0.0 .

# Run container
docker run -d -p 8005:8000 price-forecasting-service:1.0.0
```

### Kubernetes (Production)

```yaml
# Example deployment manifest
apiVersion: apps/v1
kind: Deployment
metadata:
  name: price-forecasting-service
spec:
  replicas: 3
  selector:
    matchLabels:
      app: price-forecasting-service
  template:
    metadata:
      labels:
        app: price-forecasting-service
    spec:
      containers:
        - name: price-forecasting
          image: price-forecasting-service:1.0.0
          ports:
            - containerPort: 8000
          env:
            - name: DATABASE_URL
              valueFrom:
                secretKeyRef:
                  name: db-credentials
                  key: url
```

---

## Monitoring

### Health Check

```http
GET /health
```

Response:

```json
{
  "status": "healthy",
  "service": "Price Forecasting Service",
  "version": "1.0.0",
  "models_loaded": true,
  "timestamp": "2026-04-20T10:00:00Z"
}
```

### Metrics

The service exposes Prometheus metrics at `/metrics` (when configured).

---

## Contributing

1. Create feature branch: `git checkout -b feature/your-feature`
2. Make changes and write tests
3. Run tests: `poetry run pytest`
4. Format code: `poetry run black app/`
5. Commit: `git commit -m "feat: your feature"`
6. Push and create PR

---

## License

Proprietary - SmartFund Management System

---

**Service Status**: 🟢 Active Development  
**Last Updated**: April 20, 2026
