# AIIntelligence Module

**SmartFund Management System - AI Intelligence Module**  
**Status**: 🟢 Active Development  
**Last Updated**: March 4, 2026

---

## Overview

The **AIIntelligence** module provides AI-powered analytics and insights for the SmartFund Management System. It includes three main services for intelligent fund management:

1. **SentimentAnalysisService** - Analyzes market sentiment from financial news
2. **FinancialRAGService** - Production-hardening in progress (async ingestion, pgvector retrieval, tenant-aware security)
3. **PredictiveAnalyticsService** (MVP) - Forecasts cash flows and liquidity alerts

---

## Module Structure

```
AIIntelligence/
├── services/
│   ├── SentimentAnalysisService/     ← Currently in development
│   │   ├── app/                      # FastAPI application
│   │   ├── tests/                    # Unit & integration tests
│   │   ├── Dockerfile
│   │   ├── docker-compose.yml
│   │   └── pyproject.toml            # Poetry dependencies
│   │
│   ├── FinancialRAGService/          ← MVP stub
│   │   ├── app/
│   │   ├── Dockerfile
│   │   ├── docker-compose.yml
│   │   └── pyproject.toml
│   │
│   └── PredictiveAnalyticsService/   ← MVP
│       ├── app/
│       ├── Dockerfile
│       ├── docker-compose.yml
│       └── pyproject.toml
│
├── docs/
│   ├── SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md
│   └── architecture_diagrams/
│
├── docker-compose.yml                # All AIIntelligence services
└── README.md                         # This file
```

---

## Services

### 1. Sentiment Analysis Service 📊

**Status**: 🟢 Core API Implemented  
**Technology**: Python 3.11, FastAPI, FinBERT, PostgreSQL  
**Purpose**: Analyze market sentiment from financial news

**Key Features (Phase 1)**:
- Real-time sentiment analysis for arbitrary financial text (FinBERT)
- On-demand aggregated sentiment for individual tickers based on latest news
- Basic historical sentiment series stored in PostgreSQL
- Multi-source news aggregation via provider pattern (Alpha Vantage, NewsAPI, custom crawler)
- Background processing with Celery workers (news collection, ticker analysis, cache warming)
- Redis-backed caching for ticker and article-level sentiment
- **Admin integration**: JWT + finance-admin role checks; exposed via YARP at `/api/sentiment/v1/*`; sentiment widgets on admin dashboard, funds, and flows pages (see `docs/AI_INTELLIGENCE_ADMIN_PROGRESS.md`).

**Core API Endpoints**:
- `POST /api/sentiment/v1/sentiment/analyze-text` - Analyze custom text
- `POST /api/sentiment/v1/sentiment/batch` - Analyze a batch of texts
- `GET /api/sentiment/v1/sentiment/ticker/{ticker}` - Aggregated sentiment for a ticker
- `GET /api/sentiment/v1/sentiment/history/{ticker}` - Aggregated historical sentiment trends (hourly/daily)
- `GET /api/sentiment/v1/sentiment/history/raw/{ticker}` - Raw sentiment snapshot history (debug/advanced)

**Documentation**:
- Architecture: `docs/SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md`
- Quick Start: `services/SentimentAnalysisService/QUICKSTART.md`

---

### 2. Financial RAG Service 📄

**Status**: 🟢 Active with production hardening ongoing  
**Technology**: Python 3.11, FastAPI, PostgreSQL + pgvector, Alembic  
**Purpose**: Document Q&A for funds in the admin console (Funds/Risk/Portfolio workflows)

**Current capabilities**:
- **GET** `/api/rag/v1/funds/{fundId}/documents` – returns indexed documents with ingestion status (`processing|ready|failed`).
- **POST** `/api/rag/v1/funds/{fundId}/documents` – accepts PDF upload and enqueues asynchronous ingestion.
- **POST** `/api/rag/v1/funds/{fundId}/query` – retrieves tenant-scoped chunks and returns answer + confidence + sources.
- JWT + finance-admin role checks; exposed via YARP at `/api/rag/v1/*` (FinanceAdminOnly).

---

### 3. Predictive Analytics Service 📈

**Status**: 🟢 MVP Implemented  
**Technology**: Python 3.11, FastAPI, httpx  
**Purpose**: Forecast cash flows and liquidity alerts for finance admins

**MVP Features**:
- **Flows forecast**: GET `/api/analytics/v1/flows/forecast?fundId=&horizonDays=` – uses historical flows from FundBalanceService, returns daily expected net flow and p10/p90.
- **Liquidity alerts**: GET `/api/analytics/v1/flows/liquidity-alerts?fundId=` – simple rules on recent outflows and projected outflows.
- JWT + finance-admin role checks; exposed via YARP at `/api/analytics/v1/*` (FinanceAdminOnly).
- Admin flows page and dashboard already consume these endpoints.

**Data source**: FundBalanceService `GET /api/admin/funds/flows` (forward user JWT). Set `FUND_BALANCE_SERVICE_URL` for the service to fetch flows.

**Future**: Time-series models (ARIMA/statsmodels), caching, AUM-based thresholds.

---

## Technology Stack

### Common Infrastructure

| Component | Technology | Purpose |
|-----------|-----------|---------|
| **Language** | Python 3.11+ | AI/ML services |
| **Framework** | FastAPI | REST API |
| **Database** | PostgreSQL 16 + pgvector | Data & vector storage |
| **Message Queue** | RabbitMQ | Event-driven communication |
| **Cache** | Redis | Performance optimization |
| **Task Queue** | Celery | Background jobs |
| **Container** | Docker | Deployment |
| **Orchestration** | Kubernetes | Production deployment |

### ML/AI Libraries

| Library | Purpose |
|---------|---------|
| **Transformers** | FinBERT, BERT models |
| **PyTorch** | Deep learning |
| **LangChain** | RAG pipelines |
| **scikit-learn** | Traditional ML |
| **Hugging Face** | Pre-trained models |

---

## Integration with SFMS

### Authentication

All AIIntelligence services use **IdentityService** for JWT authentication:

```
User → Frontend → YARP Gateway → AIIntelligence Service
                    ↓ (validates JWT)
```

### Event Bus (RabbitMQ)

Services publish events to `SFMS.AIIntelligence` exchange:

**Published Events**:
- `sentiment.analyzed` - When sentiment is calculated
- `sentiment.shift_detected` - When significant change occurs
- `rag.query_completed` - When RAG query finishes
- `prediction.forecast_updated` - When forecast is refreshed

**Consumed Events**:
- `portfolio.updated` - Trigger sentiment re-analysis
- `compliance.risk_check` - Trigger predictive analytics

### API Gateway (YARP)

Routes configured in main YARP gateway:

```
/api/sentiment/v1/*    → SentimentAnalysisService:8000
/api/rag/v1/*          → FinancialRAGService:8001
/api/analytics/v1/*    → PredictiveAnalyticsService:8002
```

---

## Development Setup

### Prerequisites

- Python 3.11+
- Docker Desktop
- Poetry (Python package manager)
- PostgreSQL client
- Git

### Quick Start

```bash
# Navigate to module
cd modules/AIIntelligence

# Start infrastructure (reuse from InvestorManagement)
cd ../InvestorManagement
docker-compose up -d postgres rabbitmq redis

# Go to service
cd ../AIIntelligence/services/SentimentAnalysisService

# Follow QUICKSTART.md
```

---

## Deployment

### Development

```bash
# Single service
cd services/SentimentAnalysisService
docker-compose up -d

# All AIIntelligence services
cd modules/AIIntelligence
docker-compose up -d
```

### Production (Kubernetes)

```bash
# Apply Kubernetes manifests
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/sentiment-analysis/

# Check status
kubectl get pods -n ai-intelligence
```

---

## Monitoring

### Health Checks

Each service exposes:
- `GET /health` - Basic health status
- `GET /metrics` - Prometheus metrics

### Logs

Logs are collected via:
- **Development**: Docker logs
- **Production**: ELK Stack (Elasticsearch, Logstash, Kibana)

### Metrics

Key metrics tracked:
- Request latency (p50, p95, p99)
- Throughput (requests/min)
- Error rate
- Model inference time
- Cache hit rate
- Queue depth (Celery)

---

## Testing

### Unit Tests

```bash
# Run tests for a service
cd services/SentimentAnalysisService
poetry run pytest tests/unit/
```

### Integration Tests

```bash
# Run integration tests (requires infrastructure)
poetry run pytest tests/integration/
```

### Load Tests

```bash
# Using Locust
poetry run locust -f tests/load/locustfile.py
```

---

## Documentation

### Architecture Documents

| Document | Description |
|----------|-------------|
| `docs/SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md` | Complete architecture (70+ pages) |
| `docs/SENTIMENT_ANALYSIS_SUMMARY.md` | Executive summary |
| `services/SentimentAnalysisService/QUICKSTART.md` | Implementation guide |

### API Documentation

Auto-generated Swagger/OpenAPI docs:
- Sentiment Analysis: http://localhost:8000/docs
- Financial RAG: http://localhost:8001/docs (when available)
- Predictive Analytics: http://localhost:8002/docs (when available)

---

## Roadmap

### Phase 1: Sentiment Analysis (Current) 🚧

**Timeline**: 10 weeks  
**Status**: Core sentiment API and background jobs implemented; gateway and admin UI integration done.

**Milestones**:
- ✅ Week 1-2: Foundation (FastAPI, database, FinBERT)
- ✅ Week 3-4: Core features (sentiment analysis API)
- ✅ Week 5: Background jobs (Celery workers, Redis caching, job status API)
- ✅ Week 6: Historical data (time-series aggregates, trends API, aggregate jobs)
- ✅ Week 7-8: Integration (YARP route `/api/sentiment/v1/*`, JWT + finance-admin auth, admin dashboard/funds/flows sentiment widgets – see `docs/AI_INTELLIGENCE_ADMIN_PROGRESS.md`)
- ⏳ Week 9-10: Production (RabbitMQ events, optimization, monitoring, deployment)

### Phase 2: Financial RAG (Current) 🚧

**Timeline**: In progress  
**Status**: Route integration + asynchronous ingestion + tenant-aware retrieval in implementation

**Current tasks**:
- Gateway parity on unified `/api/rag/v1/*` route with finance-admin policy
- Alembic migration lifecycle for RAG schema
- Portfolio-context frontend assistant integration

### Phase 3: Predictive Analytics (Planned) 📋

**Timeline**: TBD  
**Status**: Not started

**Key Tasks**:
- Research time-series forecasting models
- Collect historical subscription/redemption data
- Train ARIMA/LSTM models
- Build forecasting API
- Implement alert system

---

## Team

### Current Team

- **Backend Developers** (Python/FastAPI): TBD
- **ML Engineer** (Part-time): TBD
- **DevOps Engineer** (Part-time): TBD

### Skills Needed

**For Sentiment Analysis**:
- Python (async/await, type hints)
- FastAPI framework
- PostgreSQL & SQLAlchemy
- Celery & Redis
- Transformers & PyTorch
- Docker & Kubernetes

**For Future Services**:
- LangChain (for RAG)
- Vector databases (pgvector, Pinecone)
- Time-series analysis (ARIMA, LSTM)
- scikit-learn or TensorFlow

---

## Cost Estimate

### Monthly Operating Costs

| Resource | Cost | Notes |
|----------|------|-------|
| **Infrastructure** | | |
| Kubernetes nodes | $200 | 3 nodes |
| PostgreSQL | $150 | RDS or self-hosted |
| Redis | $50 | Elasticache |
| RabbitMQ | $0 | Reuse existing |
| **External APIs** | | |
| Alpha Vantage | $50 | Premium plan |
| NewsAPI | $30 | Professional plan |
| OpenAI (for RAG) | $100 | Future |
| **Optional** | | |
| NVIDIA T4 GPU | $300 | 20x faster inference |
| **Total** | **$580-880** | Per month |

---

## Security & Compliance

### Authentication
- JWT validation from IdentityService
- Role-based access control

### Data Privacy
- No personal investor data stored
- Only public financial news and market data
- GDPR compliant (no PII)

### Security Measures
- HTTPS/TLS encryption
- Rate limiting (per user/IP)
- Input validation (Pydantic)
- SQL injection protection (SQLAlchemy ORM)
- CORS restrictions

---

## Contributing

### Development Workflow

1. Create feature branch: `git checkout -b feature/your-feature`
2. Make changes
3. Run tests: `poetry run pytest`
4. Format code: `poetry run black app/`
5. Commit: `git commit -m "feat: your feature"`
6. Push and create PR

### Coding Standards

- **Style**: Black (line length: 100)
- **Linting**: Flake8
- **Type Hints**: Required for all functions
- **Tests**: Minimum 80% coverage
- **Documentation**: Docstrings for all public functions

---

## Support

### Documentation
- Architecture docs: `docs/`
- API docs: http://localhost:8000/docs
- Service Development Guide: `.claude/rules/SERVICE_DEVELOPMENT_GUIDE.md`

### Getting Help
- Check documentation first
- Ask in team chat
- Review existing InvestorManagement services for patterns

---

## License

Proprietary - SmartFund Management System

---

**Module Status**: 🟢 Active Development  
**Last Updated**: February 11, 2026  
**Next Review**: After Sentiment Analysis Phase 1 completion
