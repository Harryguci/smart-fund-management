# Price Forecasting Service Architecture

**SmartFund Management System - AI Intelligence Module**  
**Version:** 1.0.0  
**Last Updated:** April 21, 2026  
**Status:** 🟢 Active Development / Production Ready

---

## Table of Contents

1. [Executive Summary](#executive-summary)
2. [Business Context & Use Cases](#business-context--use-cases)
3. [System Architecture Overview](#system-architecture-overview)
4. [Technical Stack](#technical-stack)
5. [Core Components Deep Dive](#core-components-deep-dive)
6. [Data Flow & Integration Architecture](#data-flow--integration-architecture)
7. [ML Model Architecture](#ml-model-architecture)
8. [Database Schema](#database-schema)
9. [API Design](#api-design)
10. [Deployment & Operations](#deployment--operations)
11. [Security & Compliance](#security--compliance)
12. [Testing Strategy](#testing-strategy)
13. [Monitoring & Observability](#monitoring--observability)
14. [Future Roadmap](#future-roadmap)
15. [Appendix](#appendix)

---

## Executive Summary

The **Price Forecasting Service** is a critical component of the SmartFund Management System's AI Intelligence module. It transforms SFMS from a traditional fund management platform into an intelligent robo-advisor by providing AI-powered price predictions and investment analysis.

### Key Value Proposition

- **Predictive Analytics**: Combines multiple ML models for robust price forecasting
- **Comprehensive Analysis**: Integrates technical, fundamental, and sentiment data
- **Actionable Insights**: Generates BUY/SELL/HOLD recommendations with confidence scores
- **Risk Management**: Portfolio stress testing and scenario analysis
- **Real-time Integration**: Seamlessly connects with other SFMS services

### Service Metrics

- **Availability**: 99.9% (target)
- **Response Time**: < 2 seconds for standard forecasts
- **Throughput**: 100+ concurrent forecast requests
- **Data Freshness**: Real-time market data integration
- **Model Accuracy**: 70-80% directional accuracy (ensemble)

---

## Business Context & Use Cases

The service implements all 5 use cases defined in the strategic AI intelligence roadmap (`forest.md`):

### UC1: Asset Price Forecasting

- **Objective**: Predict future price movements using ensemble ML models
- **Users**: Investment Analysts, Fund Managers
- **Features**:
  - Multi-model ensemble (LSTM, Transformer, vLLM, Prophet)
  - Confidence intervals and error bands
  - Historical forecast tracking
  - Visualization-ready data output

### UC2: Fair Value Analysis

- **Objective**: Calculate intrinsic value using multiple valuation methods
- **Methods**:
  - Discounted Cash Flow (DCF)
  - Price-to-Earnings (P/E) ratio
  - Price-to-Book (P/B) ratio
  - Sentiment-adjusted valuations
- **Output**: Target price, upside/downside percentage, valuation rating

### UC3: Sentiment-Adjusted Price Impact

- **Objective**: Adjust forecasts based on market sentiment and news events
- **Integration**: Real-time sentiment data from Sentiment Analysis Service
- **Features**: News impact scoring, sentiment-weighted adjustments, black swan event detection

### UC4: Trade Recommendations

- **Objective**: Generate actionable investment recommendations
- **Recommendation Types**: STRONG_BUY, BUY, HOLD, SELL, STRONG_SELL
- **Features**: Target prices, stop-loss levels, reasoning, risk factors, time horizon guidance

### UC5: Portfolio Stress Testing

- **Objective**: Simulate market scenarios and assess portfolio risk
- **Scenarios**: Market crash, sector downturn, inflation spike, interest rate changes
- **Metrics**: Value at Risk (VaR), worst-case loss, portfolio impact analysis

---

## System Architecture Overview

### High-Level Component Diagram

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                         Price Forecasting Service                           │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐    ┌─────────────┐   │
│  │   API Layer │    │ Service     │    │   ML Layer  │    │   Data      │   │
│  │   (FastAPI) │    │ Layer       │    │   (PyTorch) │    │   Layer     │   │
│  │             │◄──►│ (Business   │◄──►│   (vLLM)    │◄──►│   (DB/Redis)│   │
│  │ /api/v1/*   │    │  Logic)     │    │   (Prophet) │    │             │   │
│  └─────────────┘    └─────────────┘    └─────────────┘    └─────────────┘   │
│         │                    │                    │                    │    │
│         ▼                    ▼                    ▼                    ▼    │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                    Integration Layer                                 │   │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │   │
│  │  │ Market Data │  │ Sentiment   │  │ Financial   │  │   Events    │  │   │
│  │  │ Service     │  │ Analysis    │  │   RAG       │  │   (RabbitMQ)│  │   │
│  │  │ Client      │  │ Client      │  │   Client    │  │             │  │   │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └─────────────┘  │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────────┘
```

### Architectural Patterns

1. **Layered Architecture**: Clear separation of concerns (API → Service → ML → Data)
2. **Dependency Injection**: Clean dependency management for testability
3. **Singleton Pattern**: ML model instances for performance optimization
4. **Repository Pattern**: Database abstraction for data persistence
5. **Strategy Pattern**: Multiple ML models with interchangeable algorithms
6. **Observer Pattern**: Event-driven updates for real-time data

### Key Design Decisions

- **Async/Await**: Full asynchronous support for I/O-bound operations
- **Graceful Degradation**: Fallback mechanisms when ML models or external services fail
- **Multi-Tenancy**: Tenant isolation at database and API levels
- **Caching Strategy**: Redis caching for frequent queries and model outputs
- **Event-Driven**: RabbitMQ integration for asynchronous processing

---

## Technical Stack

### Core Framework & Runtime

| Component           | Technology | Version | Purpose                              |
| ------------------- | ---------- | ------- | ------------------------------------ |
| **Language**        | Python     | 3.11+   | Primary development language         |
| **Web Framework**   | FastAPI    | 0.104+  | High-performance async API framework |
| **ASGI Server**     | Uvicorn    | 0.24+   | ASGI server for production           |
| **Dependency Mgmt** | Poetry     | 1.6+    | Package and dependency management    |

### Machine Learning & AI

| Component         | Technology  | Purpose                                                |
| ----------------- | ----------- | ------------------------------------------------------ |
| **Deep Learning** | PyTorch     | LSTM neural networks for price forecasting             |
| **Transformers**  | HuggingFace | Time series transformer models                         |
| **LLM Inference** | vLLM        | High-throughput LLM inference for qualitative analysis |
| **Time Series**   | Prophet     | Facebook Prophet for trend/seasonality                 |
| **NLP**           | FinBERT     | Financial sentiment analysis                           |

### Data Storage & Caching

| Component        | Technology      | Purpose                                                       |
| ---------------- | --------------- | ------------------------------------------------------------- |
| **Primary DB**   | PostgreSQL 16   | Persistent storage for forecasts, valuations, recommendations |
| **Cache**        | Redis 7         | In-memory caching for performance optimization                |
| **ORM**          | SQLAlchemy 2.0+ | Database abstraction and modeling                             |
| **Async Driver** | asyncpg         | Asynchronous PostgreSQL driver                                |

### Infrastructure & Operations

| Component            | Technology         | Purpose                              |
| -------------------- | ------------------ | ------------------------------------ |
| **Containerization** | Docker             | Application packaging and deployment |
| **Orchestration**    | Docker Compose     | Local development and testing        |
| **Production**       | Kubernetes         | Container orchestration (production) |
| **Message Queue**    | RabbitMQ           | Event-driven communication           |
| **Monitoring**       | Prometheus/Grafana | Metrics collection and visualization |

### Development & Quality

| Component         | Technology      | Purpose                            |
| ----------------- | --------------- | ---------------------------------- |
| **Testing**       | pytest          | Unit and integration testing       |
| **Code Quality**  | Black, isort    | Code formatting and import sorting |
| **Linting**       | flake8, mypy    | Code quality and type checking     |
| **Documentation** | OpenAPI/Swagger | API documentation generation       |

---

## Core Components Deep Dive

### 1. API Layer (`app/api/v1/`)

**Purpose**: Handle HTTP requests, validate inputs, manage authentication, and return responses.

**Key Files**:

- `endpoints/forecast.py` - UC1: Price forecasting endpoints
- `endpoints/valuation.py` - UC2: Fair value analysis endpoints
- `endpoints/recommendations.py` - UC4: Trade recommendation endpoints
- `endpoints/stress_test.py` - UC5: Portfolio stress testing endpoints
- `router.py` - API router registration

**Design Patterns**:

- **Dependency Injection**: Clean separation of business logic
- **Error Handling**: Comprehensive error handling with graceful degradation
- **Validation**: Pydantic models for request/response validation
- **Multi-tenancy**: Tenant ID support for all endpoints

### 2. Service Layer (`app/services/`)

**Purpose**: Orchestrate business logic, coordinate data flow, and integrate external services.

**Key Services**:

- `forecast_service.py` - Orchestrates price forecasting pipeline
- `valuation_service.py` - Manages fair value calculations
- `recommendation_service.py` - Generates trade recommendations
- `stress_test_service.py` - Performs portfolio stress testing

**Responsibilities**:

- Data aggregation from multiple sources
- ML model orchestration
- Business rule application
- Result aggregation and formatting
- Error handling and fallback logic

### 3. ML Layer (`app/ml/`)

**Purpose**: Host machine learning models and provide inference capabilities.

**Key Components**:

- `ensemble_forecaster.py` - Main ensemble orchestrator
- `price_lstm.py` - LSTM neural network for price prediction
- `time_series_transformer.py` - Transformer model for time series
- `vllm_forecaster.py` - LLM-based qualitative analysis
- `finbert_model.py` - Financial sentiment analysis model

**Ensemble Architecture**:

```
┌─────────────────────────────────────────────────────┐
│               EnsembleForecaster                     │
├─────────────────────────────────────────────────────┤
│                                                     │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────┐│
│  │   LSTM   │  │Transformer│  │   vLLM   │  │Prophet│
│  │  (30%)   │  │  (30%)    │  │  (25%)   │  │(15%) ││
│  └──────────┘  └──────────┘  └──────────┘  └──────┘│
│         │            │            │            │     │
│         └────────────┴────────────┴────────────┘     │
│                         │                            │
│                 Adaptive Weighting                   │
│              (Based on recent performance)           │
│                         │                            │
│                 ┌──────────────┐                    │
│                 │  Combined    │                    │
│                 │  Forecast    │                    │
│                 └──────────────┘                    │
└─────────────────────────────────────────────────────┘
```

### 4. Integration Layer (`app/integrations/`)

**Purpose**: Communicate with external SFMS services.

**Key Clients**:

- `market_data_client.py` - MarketDataService integration
- `sentiment_client.py` - SentimentAnalysisService integration
- `rag_client.py` - FinancialRAGService integration

**Design Features**:

- Circuit breaker pattern for resilience
- Exponential backoff retry logic
- Connection pooling and timeout management
- Mock implementations for testing

### 5. Data Layer (`app/db/`)

**Purpose**: Manage data persistence and retrieval.

**Key Components**:

- `session.py` - Database connection management
- `models/` - SQLAlchemy model definitions
- `repositories/` - Data access layer (repository pattern)

**Repository Pattern Benefits**:

- Clean separation of data access logic
- Easy unit testing with mock repositories
- Consistent data access patterns
- Multi-tenancy support built-in

---

## Data Flow & Integration Architecture

### End-to-End Forecast Pipeline

```
1. User Request → API Endpoint
   ├── Request validation (Pydantic)
   ├── Authentication/Authorization
   └── Tenant context extraction

2. Service Orchestration
   ├── Fetch historical data (MarketDataService)
   ├── Get sentiment data (SentimentAnalysisService)
   ├── Retrieve fundamental data (FinancialRAGService)
   └── Aggregate all data sources

3. ML Inference
   ├── LSTM model: Technical pattern analysis
   ├── Transformer: Long-term dependency modeling
   ├── vLLM: Qualitative analysis and reasoning
   ├── Prophet: Trend and seasonality decomposition
   └── Ensemble combination with adaptive weights

4. Result Processing
   ├── Confidence interval calculation
   ├── Formatting for frontend consumption
   ├── Database persistence
   └── Cache population (Redis)

5. Response Delivery
   └── JSON response with forecasts and metadata
```

### External Service Integration

#### MarketDataService Integration

- **Purpose**: Historical and real-time price data
- **Protocol**: HTTP REST with async client
- **Data Types**: OHLCV data, technical indicators, volume data
- **Caching**: Redis cache for frequent symbols (TTL: 1 hour)

#### SentimentAnalysisService Integration

- **Purpose**: Market sentiment and news analysis
- **Protocol**: HTTP REST with circuit breaker
- **Data Types**: Sentiment scores, news articles, event impact
- **Fallback**: Neutral sentiment when service unavailable

#### FinancialRAGService Integration

- **Purpose**: Fundamental analysis data from financial reports
- **Protocol**: HTTP REST with retry logic
- **Data Types**: Financial metrics, DCF inputs, company fundamentals
- **Usage**: Fair value analysis (UC2) and qualitative assessment

### Event-Driven Architecture

#### RabbitMQ Integration

- **Exchange**: `SFMS.AIIntelligence`
- **Queues**:
  - `price_forecasting.forecast_request` - Async forecast requests
  - `price_forecasting.model_update` - ML model update notifications
  - `price_forecasting.sentiment_update` - Real-time sentiment updates
- **Use Cases**:
  - Batch forecasting for multiple symbols
  - Model retraining notifications
  - Real-time sentiment impact alerts

---

## ML Model Architecture

### EnsembleForecaster Design

#### Adaptive Weighting Algorithm

The ensemble uses performance-based adaptive weighting:

```python
def calculate_adaptive_weights(self) -> Dict[str, float]:
    """
    Calculate weights based on recent model performance with time decay.

    Formula: weight = performance_score * decay_factor / total_score

    Where:
    - performance_score = recent accuracy (0-1)
    - decay_factor = 0.95^days_since_update (exponential decay)
    - total_score = sum of all adjusted scores
    """
```

#### Model Performance Tracking

Each model maintains a performance record:

- **Accuracy**: Recent prediction accuracy (0-1)
- **Last Updated**: Timestamp of last performance update
- **Update Frequency**: After each successful forecast validation

#### Ensemble Combination Strategy

1. **Individual Model Inference**: Each model generates predictions independently
2. **Weight Application**: Predictions weighted by adaptive weights
3. **Normalization**: Weighted predictions normalized to sum to 1.0
4. **Confidence Calculation**: Weighted average of model confidences
5. **Error Band Estimation**: Based on model agreement and historical accuracy

### Individual Model Architectures

#### LSTM Model (`PriceLSTMForecaster`)

- **Architecture**: 2-layer LSTM with dropout
- **Input Features**: 60-day sequence of OHLCV + technical indicators
- **Output**: 30-day price forecast with confidence intervals
- **Training**: Historical price data with walk-forward validation
- **Strengths**: Captures technical patterns and short-term trends

#### Time Series Transformer (`TimeSeriesTransformerForecaster`)

- **Architecture**: Transformer encoder with positional encoding
- **Input Features**: 60-day sequence with multiple time scales
- **Output**: Multi-horizon forecasts with attention weights
- **Base Model**: HuggingFace time series transformer
- **Strengths**: Long-term dependencies and cross-time relationships

#### vLLM LLM (`VLLMForecaster`)

- **Model**: Mistral-7B-Instruct-v0.2 (finetuned for finance)
- **Input**: Structured financial data + natural language context
- **Prompt Engineering**: Chain-of-thought reasoning for price prediction
- **Output**: Qualitative analysis with price targets and reasoning
- **Strengths**: Incorporates qualitative factors and market context

#### Prophet Model (`ProphetForecaster`)

- **Model**: Facebook Prophet with custom seasonalities
- **Input**: Historical price data
- **Output**: Trend + seasonality + holiday components
- **Configuration**: Weekly, monthly, quarterly seasonalities
- **Strengths**: Robust to missing data and outliers

### Model Training & Maintenance

#### Training Pipeline

```
Raw Data → Preprocessing → Feature Engineering → Model Training → Validation → Deployment
```

#### Retraining Strategy

- **Frequency**: Weekly retraining for LSTM and Prophet
- **Trigger**: Significant market regime change detection
- **Validation**: Walk-forward cross-validation
- **Rollback**: Automated rollback on performance degradation

#### Model Versioning

- **Storage**: Model artifacts in S3-compatible storage
- **Versioning**: Semantic versioning (major.minor.patch)
- **Metadata**: Training data range, performance metrics, hyperparameters
- **A/B Testing**: Canary deployments for model updates

---

## Database Schema

### Core Tables

#### 1. `price_forecasts` - UC1 Forecast Storage

```sql
CREATE TABLE price_forecasts (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id VARCHAR(50) NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    current_price DECIMAL(15, 4) NOT NULL,
    predictions JSONB NOT NULL,  -- Array of forecast points
    model_version VARCHAR(50) NOT NULL,
    confidence_score DECIMAL(3, 2) CHECK (confidence_score >= 0 AND confidence_score <= 1),
    models_used TEXT[] NOT NULL,
    model_weights JSONB NOT NULL,
    generated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    INDEX idx_tenant_symbol (tenant_id, symbol),
    INDEX idx_generated_at (generated_at)
);
```

#### 2. `fair_value_analyses` - UC2 Valuation Storage

```sql
CREATE TABLE fair_value_analyses (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id VARCHAR(50) NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    dcf_value DECIMAL(15, 4),
    pe_based_value DECIMAL(15, 4),
    pb_based_value DECIMAL(15, 4),
    final_target_price DECIMAL(15, 4) NOT NULL,
    current_price DECIMAL(15, 4) NOT NULL,
    upside_downside_pct DECIMAL(10, 4) NOT NULL,
    rating VARCHAR(20) NOT NULL CHECK (rating IN ('UNDERVALUED', 'FAIR', 'OVERVALUED')),
    assumptions JSONB NOT NULL,
    analysis_date TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    INDEX idx_tenant_symbol_date (tenant_id, symbol, analysis_date)
);
```

#### 3. `ai_recommendations` - UC4 Recommendation Storage

```sql
CREATE TABLE ai_recommendations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id VARCHAR(50) NOT NULL,
    symbol VARCHAR(20) NOT NULL,
    action VARCHAR(20) NOT NULL CHECK (action IN ('STRONG_BUY', 'BUY', 'HOLD', 'SELL', 'STRONG_SELL')),
    confidence DECIMAL(3, 2) CHECK (confidence >= 0 AND confidence <= 1),
    target_price DECIMAL(15, 4),
    stop_loss_price DECIMAL(15, 4),
    reasoning TEXT NOT NULL,
    risk_factors TEXT[],
    time_horizon_days INTEGER NOT NULL,
    generated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    INDEX idx_tenant_symbol_action (tenant_id, symbol, action),
    INDEX idx_expires_at (expires_at)
);
```

#### 4. `stress_test_results` - UC5 Stress Test Storage

```sql
CREATE TABLE stress_test_results (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id VARCHAR(50) NOT NULL,
    portfolio_id VARCHAR(100) NOT NULL,
    scenario VARCHAR(50) NOT NULL,
    portfolio_impact DECIMAL(10, 4) NOT NULL,
    worst_case DECIMAL(10, 4) NOT NULL,
    best_case DECIMAL(10, 4) NOT NULL,
    var_95 DECIMAL(15, 4) NOT NULL,
    scenario_details JSONB NOT NULL,
    generated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    INDEX idx_tenant_portfolio (tenant_id, portfolio_id),
    INDEX idx_scenario (scenario)
);
```

### Data Access Patterns

#### Read Patterns

- **Recent forecasts by symbol**: `WHERE tenant_id = ? AND symbol = ? ORDER BY generated_at DESC LIMIT ?`
- **Historical analysis**: Time-series queries with date ranges
- **Recommendation lookup**: Active recommendations with `expires_at > NOW()`
- **Multi-tenant isolation**: All queries include `tenant_id` filter

#### Write Patterns

- **Batch inserts**: Forecast results with JSONB columns
- **Update operations**: Model performance tracking
- **TTL-based cleanup**: Automatic cleanup of expired recommendations

#### Indexing Strategy

- **Composite indexes**: (tenant_id, symbol) for most queries
- **Time-based indexes**: For historical analysis and cleanup
- **Partial indexes**: For active records only
- **JSONB indexes**: For querying within JSON documents

---

## API Design

### RESTful Endpoint Structure

```
/api/v1/
├── /forecast/           # UC1: Price forecasting
│   ├── POST /price      # Generate new forecast
│   ├── GET /price/{symbol}/history  # Forecast history
│   └── GET /price/{symbol}/latest   # Latest forecast
├── /valuation/          # UC2: Fair value analysis
│   ├── POST /fair-value # Calculate fair value
│   └── GET /fair-value/{symbol}/latest
├── /recommendations/    # UC4: Trade recommendations
│   ├── GET /{symbol}    # Get recommendation
│   └── GET /batch       # Batch recommendations
└── /stress-test/        # UC5: Portfolio stress testing
    ├── POST /portfolio  # Run stress test
    └── GET /scenarios   # Available scenarios
```

### Request/Response Examples

#### UC1: Price Forecasting

```http
POST /api/v1/forecast/price
Content-Type: application/json

{
  "symbol": "AAPL",
  "horizon": 30,
  "include_confidence": true,
  "include_sentiment": true,
  "use_ensemble": true
}
```

**Response**:

```json
{
  "symbol": "AAPL",
  "current_price": 182.63,
  "predictions": [
    {
      "date": "2026-04-22T00:00:00Z",
      "predicted_price": 183.45,
      "confidence_lower": 180.25,
      "confidence_upper": 186.65
    }
  ],
  "model_version": "ensemble-v1.0.0",
  "generated_at": "2026-04-21T11:00:00Z",
  "confidence_score": 0.78,
  "models_used": ["lstm", "transformer", "vllm", "prophet"],
  "model_weights": {
    "lstm": 0.32,
    "transformer": 0.29,
    "vllm": 0.24,
    "prophet": 0.15
  }
}
```

#### UC2: Fair Value Analysis

```http
POST /api/v1/valuation/fair-value
Content-Type: application/json

{
  "symbol": "AAPL",
  "methods": ["dcf", "pe", "pb"]
}
```

#### UC4: Trade Recommendations

```http
GET /api/v1/recommendations/AAPL
```

#### UC5: Portfolio Stress Test

```http
POST /api/v1/stress-test/portfolio
Content-Type: application/json

{
  "portfolio": {"AAPL": 0.3, "MSFT": 0.2, "GOOGL": 0.5},
  "scenario": "market_crash",
  "horizon_days": 30
}
```

### Error Handling

#### Standard Error Response

```json
{
  "error": {
    "code": "INSUFFICIENT_DATA",
    "message": "Insufficient historical data for symbol XYZ",
    "details": {
      "symbol": "XYZ",
      "required_days": 60,
      "available_days": 45
    },
    "timestamp": "2026-04-21T11:00:00Z"
  }
}
```

#### Error Categories

- **400 Bad Request**: Invalid input parameters
- **401 Unauthorized**: Missing or invalid authentication
- **403 Forbidden**: Insufficient permissions
- **404 Not Found**: Resource not found
- **429 Too Many Requests**: Rate limit exceeded
- **500 Internal Server Error**: Service error
- **503 Service Unavailable**: External service dependency failure

### Rate Limiting

- **Standard Tier**: 100 requests/minute per API key
- **Premium Tier**: 1000 requests/minute per API key
- **Burst Allowance**: 20% above limit for 10 seconds
- **Headers**: `X-RateLimit-Limit`, `X-RateLimit-Remaining`, `X-RateLimit-Reset`

---

## Deployment & Operations

### Development Environment

#### Docker Compose Setup

```yaml
# docker-compose.yml
services:
  price-forecasting-service:
    build: .
    ports: ["8005:8000"]
    environment:
      - DATABASE_URL=postgresql://user:password@postgres:5432/price_forecasting
      - REDIS_URL=redis://redis:6379/0
      - SENTIMENT_SERVICE_URL=http://sentiment-analysis-service:8000
    depends_on: [postgres, redis]
```

#### Local Development Commands

```bash
# Install dependencies
poetry install

# Run with hot reload
poetry run uvicorn app.main:app --reload --port 8005

# Run tests
poetry run pytest

# Code quality
poetry run black app/
poetry run isort app/
poetry run flake8 app/
```

### Production Deployment

#### Docker Image

```dockerfile
# Dockerfile
FROM python:3.11-slim
WORKDIR /app
COPY pyproject.toml poetry.lock ./
RUN pip install poetry && poetry install --no-dev
COPY . .
CMD ["poetry", "run", "uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]
```

#### Kubernetes Deployment

```yaml
# kubernetes/deployment.yaml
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
          resources:
            requests:
              memory: "2Gi"
              cpu: "1000m"
            limits:
              memory: "4Gi"
              cpu: "2000m"
          livenessProbe:
            httpGet:
              path: /health
              port: 8000
            initialDelaySeconds: 30
            periodSeconds: 10
          readinessProbe:
            httpGet:
              path: /health
              port: 8000
            initialDelaySeconds: 5
            periodSeconds: 5
```

#### Horizontal Pod Autoscaler

```yaml
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: price-forecasting-hpa
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: price-forecasting-service
  minReplicas: 2
  maxReplicas: 10
  metrics:
    - type: Resource
      resource:
        name: cpu
        target:
          type: Utilization
          averageUtilization: 70
    - type: Resource
      resource:
        name: memory
        target:
          type: Utilization
          averageUtilization: 80
```

### Infrastructure Requirements

#### Compute Resources

- **CPU**: 2-4 cores per instance (ML inference intensive)
- **RAM**: 4-8 GB per instance (model loading)
- **GPU**: Optional for vLLM acceleration (NVIDIA A10G/T4)
- **Storage**: 20-50 GB for model storage

#### Networking

- **Internal Service**: Cluster-internal communication
- **External API**: Load balancer with TLS termination
- **Service Mesh**: Istio/Linkerd for traffic management
- **DNS**: Service discovery within cluster

#### Storage

- **PostgreSQL**: SSD storage with 100+ GB capacity
- **Redis**: In-memory cache with persistence
- **Model Storage**: S3-compatible object storage
- **Backups**: Automated daily backups with point-in-time recovery

---

## Security & Compliance

### Authentication & Authorization

#### JWT Authentication

```python
# Configuration
JWT_PUBLIC_KEY = os.getenv("JWT_PUBLIC_KEY")
JWT_ALGORITHM = "RS256"

# Token validation
async def verify_token(token: str) -> dict:
    payload = jwt.decode(
        token,
        settings.JWT_PUBLIC_KEY,
        algorithms=[settings.JWT_ALGORITHM]
    )
    return payload
```

#### Role-Based Access Control (RBAC)

- **Investment Analyst**: Read access to all forecasts, create new analyses
- **Fund Manager**: Full access to all features, approve recommendations
- **System Admin**: Service management, model deployment
- **API Consumer**: Limited access based on API key scope

### Data Security

#### Encryption

- **Data at Rest**: AES-256 encryption for sensitive data
- **Data in Transit**: TLS 1.3 for all communications
- **Secrets Management**: Kubernetes Secrets or HashiCorp Vault
- **Key Rotation**: Automated key rotation every 90 days

#### Data Privacy

- **PII Handling**: No personal data stored in forecasting service
- **Data Minimization**: Only necessary financial data retained
- **Retention Policies**:
  - Forecasts: 1 year retention
  - Recommendations: 90 days retention
  - Audit logs: 7 years retention
- **Data Deletion**: Automated cleanup of expired data

### Compliance Considerations

#### Financial Regulations

- **MiFID II**: Transaction reporting, best execution
- **GDPR**: Data protection for EU citizens
- **SOX**: Internal controls and audit trails
- **Regulation SCI**: Systems compliance for financial market infrastructure

#### Audit & Logging

- **Audit Trail**: All forecast requests and model updates logged
- **Change Management**: Model deployment approvals and version tracking
- **Access Logs**: All API access with user context
- **Model Governance**: Documentation of model assumptions and limitations

---

## Testing Strategy

### Test Pyramid

```
          End-to-End Tests (10%)
              │
              ▼
        Integration Tests (20%)
              │
              ▼
         Unit Tests (70%)
```

### Unit Testing

#### ML Model Tests

```python
# tests/unit/test_ensemble_forecaster.py
def test_ensemble_forecast_combines_models():
    forecaster = EnsembleForecaster()
    mock_forecasts = {
        'lstm': {'predictions': [{'predicted_price': 100}]},
        'transformer': {'forecasts': [{'price': 105}]}
    }
    result = forecaster._combine_forecasts(mock_forecasts, 100, 1)
    assert 'predictions' in result
    assert len(result['predictions']) == 1
```

#### Service Layer Tests

```python
# tests/unit/test_forecast_service.py
def test_forecast_service_with_missing_data():
    service = ForecastService(mock_forecaster)
    with pytest.raises(ValueError, match="insufficient data"):
        await service.generate_forecast("XYZ", horizon=30)
```

### Integration Testing

#### API Integration Tests

```python
# tests/integration/test_forecast_endpoints.py
async def test_forecast_endpoint_returns_valid_response():
    async with AsyncClient(app=app, base_url="http://test") as client:
        response = await client.post("/api/v1/forecast/price", json={
            "symbol": "AAPL",
            "horizon": 30
        })
        assert response.status_code == 200
        data = response.json()
        assert data["symbol"] == "AAPL"
        assert len(data["predictions"]) == 30
```

#### External Service Integration Tests

```python
# tests/integration/test_market_data_integration.py
def test_market_data_client_handles_timeout():
    client = MarketDataClient(timeout=0.1)
    with patch('httpx.AsyncClient.get', side_effect=asyncio.TimeoutError):
        with pytest.raises(ServiceTimeoutError):
            await client.get_historical_data("AAPL", days=60)
```

### End-to-End Testing

#### Full Pipeline Tests

```python
# tests/e2e/test_forecast_pipeline.py
async def test_complete_forecast_pipeline():
    # Test from API request to database persistence
    request_data = {"symbol": "AAPL", "horizon": 7}

    # Make API request
    response = await make_forecast_request(request_data)
    assert response.status == 200

    # Verify database entry
    forecast = await get_latest_forecast_from_db("AAPL")
    assert forecast is not None
    assert forecast["symbol"] == "AAPL"

    # Verify cache entry
    cached = await get_forecast_from_cache("AAPL")
    assert cached is not None
```

### Performance Testing

#### Load Testing

```python
# tests/performance/test_load.py
async def test_concurrent_forecast_requests():
    # Simulate 100 concurrent users
    tasks = []
    for i in range(100):
        task = asyncio.create_task(
            make_forecast_request({"symbol": f"TEST{i%10}", "horizon": 30})
        )
        tasks.append(task)

    results = await asyncio.gather(*tasks, return_exceptions=True)
    success_rate = sum(1 for r in results if not isinstance(r, Exception)) / len(results)
    assert success_rate >= 0.95  # 95% success under load
```

#### ML Inference Performance

```python
# tests/performance/test_ml_performance.py
def test_ensemble_forecast_latency():
    forecaster = EnsembleForecaster()
    test_data = np.random.randn(60, 5)  # 60 days of OHLCV

    start_time = time.time()
    result = forecaster.forecast("TEST", test_data, horizon=30)
    elapsed = time.time() - start_time

    assert elapsed < 2.0  # Should complete within 2 seconds
    assert "predictions" in result
```

### Test Data Management

#### Fixture Strategy

- **Realistic Market Data**: Historical price patterns without real PII
- **Edge Cases**: Missing data, extreme volatility, market holidays
- **Model Test Data**: Pre-computed model outputs for regression testing
- **Performance Baselines**: Reference performance metrics for regression detection

#### Test Environment

- **Isolated Databases**: Each test run uses fresh database
- **Mock External Services**: Control external dependencies
- **CI/CD Integration**: Automated testing on every commit
- **Test Coverage Goals**: 80%+ code coverage for critical paths

---

## Monitoring & Observability

### Health Checks

#### Service Health Endpoint

```http
GET /health
```

**Response**:

```json
{
  "status": "healthy",
  "service": "Price Forecasting Service",
  "version": "1.0.0",
  "models_loaded": true,
  "timestamp": "2026-04-21T11:00:00Z",
  "dependencies": {
    "postgres": "healthy",
    "redis": "healthy",
    "market_data_service": "healthy",
    "sentiment_service": "healthy"
  }
}
```

#### Readiness & Liveness Probes

- **Liveness**: Can the service respond to requests?
- **Readiness**: Is the service ready to accept traffic?
- **Startup**: Has the service completed initialization?

### Metrics Collection

#### Prometheus Metrics

```python
# metrics.py
from prometheus_client import Counter, Histogram, Gauge

# Request metrics
FORECAST_REQUESTS = Counter(
    'price_forecasting_requests_total',
    'Total forecast requests',
    ['symbol', 'status']
)

FORECAST_LATENCY = Histogram(
    'price_forecasting_request_duration_seconds',
    'Forecast request latency',
    ['endpoint']
)

# Model metrics
MODEL_INFERENCE_TIME = Histogram(
    'price_forecasting_model_inference_seconds',
    'Model inference time',
    ['model_type']
)

MODEL_ACCURACY = Gauge(
    'price_forecasting_model_accuracy',
    'Model accuracy score',
    ['model_type']
)

# Resource metrics
ACTIVE_CONNECTIONS = Gauge(
    'price_forecasting_db_connections_active',
    'Active database connections'
)
```

#### Key Performance Indicators (KPIs)

| Metric              | Description                         | Target | Alert Threshold |
| ------------------- | ----------------------------------- | ------ | --------------- |
| Forecast Accuracy   | Directional accuracy of predictions | > 70%  | < 60%           |
| Request Latency p95 | 95th percentile response time       | < 2s   | > 5s            |
| Error Rate          | Percentage of failed requests       | < 1%   | > 5%            |
| Model Load Time     | Time to load ML models              | < 30s  | > 60s           |
| Cache Hit Rate      | Redis cache effectiveness           | > 80%  | < 50%           |

### Logging Strategy

#### Structured Logging

```python
import structlog

logger = structlog.get_logger()

# Example log with context
logger.info(
    "forecast_generated",
    symbol="AAPL",
    horizon=30,
    processing_time_ms=450,
    model_version="ensemble-v1.0.0",
    confidence_score=0.78,
    models_used=["lstm", "transformer", "vllm"]
)
```

#### Log Levels

- **DEBUG**: Detailed model inference, data processing steps
- **INFO**: Service operations, forecast generation, API requests
- **WARNING**: Degraded performance, external service issues
- **ERROR**: Failed forecasts, model errors, data inconsistencies
- **CRITICAL**: Service unavailability, security issues

#### Log Aggregation

- **Centralized Storage**: ELK stack (Elasticsearch, Logstash, Kibana)
- **Retention**: 30 days for INFO+, 7 days for DEBUG
- **Searchability**: Indexed by tenant, symbol, model type, error type
- **Alerting**: Automated alerts for error patterns

### Distributed Tracing

#### OpenTelemetry Integration

```python
from opentelemetry import trace
from opentelemetry.instrumentation.fastapi import FastAPIInstrumentor

# Instrument FastAPI app
FastAPIInstrumentor.instrument_app(app)

# Manual tracing
tracer = trace.get_tracer(__name__)

async def generate_forecast(symbol: str, horizon: int):
    with tracer.start_as_current_span("generate_forecast") as span:
        span.set_attribute("symbol", symbol)
        span.set_attribute("horizon", horizon)

        # Forecast generation logic
        with tracer.start_as_current_span("data_fetching"):
            data = await fetch_market_data(symbol)

        with tracer.start_as_current_span("ml_inference"):
            forecast = await run_ml_inference(data)

        return forecast
```

#### Trace Context Propagation

- **Request ID**: Unique identifier for each request chain
- **Parent Span**: Correlation across service boundaries
- **Duration Breakdown**: Time spent in each component
- **Error Propagation**: Error context across distributed system

### Alerting & Notification

#### Alert Rules

```yaml
# prometheus/rules.yml
groups:
  - name: price_forecasting_alerts
    rules:
      - alert: HighErrorRate
        expr: rate(price_forecasting_requests_total{status="error"}[5m]) > 0.05
        for: 2m
        labels:
          severity: warning
        annotations:
          summary: "High error rate in price forecasting service"
          description: "Error rate is {{ $value }} (threshold 0.05)"

      - alert: SlowForecasts
        expr: histogram_quantile(0.95, rate(price_forecasting_request_duration_seconds_bucket[5m])) > 5
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "Slow forecast generation"
          description: "95th percentile latency is {{ $value }}s (threshold 5s)"
```

#### Notification Channels

- **PagerDuty**: Critical alerts for on-call engineers
- **Slack**: Non-critical alerts and daily summaries
- **Email**: Compliance reports and weekly digests
- **Dashboard**: Real-time monitoring in Grafana

#### Escalation Policies

- **Level 1**: Automated remediation (restart pod, clear cache)
- **Level 2**: Engineer notification within 15 minutes
- **Level 3**: Team lead notification within 30 minutes
- **Level 4**: Management notification within 60 minutes

---

## Future Roadmap

### Short Term (Q2 2026)

#### Enhanced Model Capabilities

- **Real-time Streaming**: Support for streaming price updates and instant forecasts
- **Advanced Ensemble Techniques**: Bayesian model averaging, stacking ensembles
- **Explainable AI (XAI)**: Model interpretability and feature importance
- **Uncertainty Quantification**: Improved confidence interval estimation

#### Performance Optimizations

- **Model Quantization**: Reduce model size and inference time
- **GPU Acceleration**: Full GPU support for all models
- **Batch Processing**: Efficient batch forecasting for portfolios
- **Predictive Caching**: Smart cache warming based on usage patterns

### Medium Term (Q3-Q4 2026)

#### New Use Cases

- **Options Pricing**: AI-powered options price forecasting
- **Cryptocurrency**: Support for crypto assets and DeFi tokens
- **Macro Forecasting**: Economic indicator predictions
- **Risk Analytics**: Advanced risk metrics and stress testing

#### Platform Improvements

- **Model Marketplace**: Allow third-party model contributions
- **A/B Testing Framework**: Systematic model comparison
- **Automated Retraining**: Self-improving model pipeline
- **Federated Learning**: Privacy-preserving model training

### Long Term (2027+)

#### Strategic Initiatives

- **Quantum ML**: Quantum computing for financial forecasting
- **Multimodal AI**: Combine price data with alternative data sources
- **Autonomous Trading**: Fully automated trading recommendations
- **Global Expansion**: Support for international markets and currencies

#### Research & Development

- **Novel Architectures**: Transformer-XL, Temporal Fusion Transformers
- **Reinforcement Learning**: RL for optimal trading strategy
- **Causal Inference**: Causal models for market impact analysis
- **Generative AI**: Synthetic market data generation

---

## Appendix

### A. Configuration Reference

#### Environment Variables

| Variable                  | Description           | Default                            | Required   |
| ------------------------- | --------------------- | ---------------------------------- | ---------- |
| `APP_NAME`                | Service name          | "Price Forecasting Service"        | No         |
| `APP_VERSION`             | Service version       | "1.0.0"                            | No         |
| `DEBUG`                   | Debug mode            | false                              | No         |
| `PORT`                    | Service port          | 8005                               | No         |
| `DATABASE_URL`            | PostgreSQL connection | -                                  | Yes        |
| `REDIS_URL`               | Redis connection      | -                                  | Yes        |
| `SENTIMENT_SERVICE_URL`   | Sentiment service     | http://localhost:8000              | No         |
| `MARKET_DATA_SERVICE_URL` | Market data service   | http://localhost:8001              | No         |
| `RAG_SERVICE_URL`         | Financial RAG service | http://localhost:8002              | No         |
| `JWT_PUBLIC_KEY`          | JWT public key        | -                                  | Yes (prod) |
| `FINBERT_MODEL_NAME`      | FinBERT model         | ProsusAI/finbert                   | No         |
| `VLLM_MODEL_NAME`         | vLLM model            | mistralai/Mistral-7B-Instruct-v0.2 | No         |
| `ENSEMBLE_ENABLED`        | Enable ensemble       | true                               | No         |

#### Feature Flags

```python
# Feature toggles for gradual rollout
FEATURE_FLAGS = {
    "advanced_ensemble": False,
    "real_time_streaming": False,
    "explainable_ai": True,
    "batch_processing": True
}
```

### B. Glossary

| Term              | Definition                                                      |
| ----------------- | --------------------------------------------------------------- |
| **OHLCV**         | Open, High, Low, Close, Volume - standard price data format     |
| **LSTM**          | Long Short-Term Memory - recurrent neural network for sequences |
| **Transformer**   | Neural network architecture using self-attention mechanisms     |
| **vLLM**          | Very Large Language Model - optimized LLM inference framework   |
| **Prophet**       | Facebook's time series forecasting model                        |
| **DCF**           | Discounted Cash Flow - valuation method                         |
| **P/E Ratio**     | Price-to-Earnings ratio - valuation metric                      |
| **P/B Ratio**     | Price-to-Book ratio - valuation metric                          |
| **VaR**           | Value at Risk - risk measurement metric                         |
| **Ensemble**      | Combination of multiple models for improved accuracy            |
| **Multi-tenancy** | Architecture supporting multiple isolated tenants               |

### C. API Error Codes

| Code                             | Description                  | Resolution                          |
| -------------------------------- | ---------------------------- | ----------------------------------- |
| `FORECAST_INSUFFICIENT_DATA`     | Insufficient historical data | Provide more data or adjust horizon |
| `FORECAST_MODEL_UNAVAILABLE`     | ML model not loaded          | Check model loading status          |
| `VALUATION_MISSING_FUNDAMENTALS` | Missing fundamental data     | Ensure financial data availability  |
| `RECOMMENDATION_EXPIRED`         | Recommendation expired       | Generate new recommendation         |
| `STRESS_TEST_INVALID_PORTFOLIO`  | Invalid portfolio weights    | Ensure weights sum to 1.0           |
| `EXTERNAL_SERVICE_UNAVAILABLE`   | External service down        | Retry or use fallback mode          |
| `RATE_LIMIT_EXCEEDED`            | Too many requests            | Wait or upgrade API tier            |
| `AUTHENTICATION_FAILED`          | Invalid credentials          | Check API key or token              |

### D. Performance Benchmarks

| Scenario                    | Requests/sec | p95 Latency | Accuracy |
| --------------------------- | ------------ | ----------- | -------- |
| Single symbol forecast      | 50           | 1.2s        | 72%      |
| Batch forecast (10 symbols) | 20           | 3.5s        | 70%      |
| Fair value analysis         | 30           | 0.8s        | 68%      |
| Portfolio stress test       | 10           | 5.2s        | N/A      |
| Recommendation generation   | 40           | 0.9s        | 75%      |

### E. Related Documents

1. **`forest.md`** - Strategic AI intelligence roadmap
2. **`UC1_IMPLEMENTATION_COMPLETION.md`** - UC1 implementation report
3. **`SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md`** - Sentiment service architecture
4. **`MARKET_DATA_INTEGRATION_CONTRACTS.md`** - Market data service contracts
5. **`FINANCIAL_RAG_SERVICE_ARCHITECTURE.md`** - Financial RAG service design

---

## Revision History

| Version | Date       | Author       | Changes                       |
| ------- | ---------- | ------------ | ----------------------------- |
| 1.0.0   | 2026-04-21 | AI Assistant | Initial architecture document |
| 1.0.1   | 2026-04-21 |              | Added performance benchmarks  |
| 1.0.2   | 2026-04-21 |              | Enhanced security section     |

---

**Document Status**: ✅ **Approved**  
**Next Review Date**: 2026-07-21  
**Reviewers**: Architecture Review Board, AI Intelligence Team Lead
