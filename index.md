# Smart Fund Management System (SFMS) — Project Index

**Last Updated:** May 17, 2026  
**Status:** Active Development

---

## 1. Project Overview

SFMS is a microservices platform for fund management companies and investors. It combines **.NET 10** services (ABP Framework and ASP.NET Core Minimal APIs), **Python FastAPI** AI services, and a **Next.js 16** web application behind a unified **YARP API Gateway**.

### Key Goals

- **Investor lifecycle**: Registration, eKYC, profiling, compliance, wallets, deposits/withdrawals.
- **Portfolio & trading**: Holdings, orders, market data (Vietnam equities), rebalancing, liquidation.
- **Fund accounting**: Automated NAV calculation, holdings sync, valuation APIs.
- **AI intelligence**: Sentiment analysis, cash-flow forecasting, price forecasting, financial RAG, news ingestion, and ETL pipelines.

---

## 2. Architecture Map

```mermaid
flowchart TB
    subgraph clients [Clients]
        FE[smartfund-frontend<br/>Next.js 16]
    end

    subgraph edge [Edge]
        GW[API Gateway<br/>YARP :5000]
    end

    subgraph investor [InvestorManagement — 11 services]
        ID[Identity ABP]
        IP[InvestorProfile ABP]
        EK[eKYC ABP]
        CP[Compliance ABP]
        AU[Audit ABP]
        FB[FundBalance Minimal]
        PY[Payment Minimal]
        NT[Notification Minimal]
        MD[MarketData Minimal]
        TR[Trading Minimal]
        VS[VnStock Minimal]
    end

    subgraph ai [AIIntelligence — 6 services]
        SA[Sentiment FastAPI]
        RAG[Financial RAG FastAPI]
        PA[Predictive Analytics FastAPI]
        PF[Price Forecasting FastAPI]
        NC[News Crawler FastAPI]
        ETL[ETL Pipeline .NET]
    end

    subgraph accounting [Accounting — 1 service]
        AC[AccountingService ABP]
    end

    subgraph infra [Shared Infrastructure]
        PG[(PostgreSQL + pgvector)]
        RD[(Redis)]
        MQ[(RabbitMQ)]
    end

    FE --> GW
    GW --> investor
    GW --> ai
    GW --> accounting
    investor --> infra
    ai --> infra
    accounting --> infra
    investor -.->|events| MQ
    ai -.->|events| MQ
```

### A. Unified API Gateway

**Location:** `gateway/`  
Single entry point for browser and service clients: JWT validation, CORS, rate limiting, path transforms, and OpenTelemetry.

| Concern | Detail |
|--------|--------|
| Stack | ASP.NET Core, YARP reverse proxy |
| Local URL | `http://localhost:5000` (Docker: `5000→8080`) |
| Auth | JWT from IdentityService; finance-admin policies on selected AI routes |

**Primary API routes** (gateway path → backend):

| Domain | Gateway path | Backend service |
|--------|--------------|-----------------|
| Identity / OIDC | `/api/identity/*`, `/connect/*`, `/api/account/*` | IdentityService |
| Investor profile | `/api/investor-profile/*`, `/api/investors/v1/*` | InvestorProfileService |
| eKYC | `/api/ekyc/*` | EkycService |
| Audit | `/api/audit/*` | AuditService |
| Fund balances / NAV queries | `/api/fund-balance/*`, `/api/admin/funds/*` | FundBalanceService |
| Payments | `/api/payments/*` | PaymentService |
| Notifications | `/api/notification/*`, `/api/notifications/*` | NotificationService |
| Market data | `/api/market-data/*` | MarketDataService |
| Trading / portfolio ops | `/api/trading/*`, `/api/admin/trading/*` | TradingService |
| Sentiment | `/api/sentiment/v1/*` | SentimentAnalysisService |
| Cash-flow analytics | `/api/analytics/v1/*`, `/api/predictive/*` | PredictiveAnalyticsService |
| Price forecasting | `/api/ai-intelligence/price-forecasting/v1/*` | PriceForecastingService |
| Financial RAG | `/api/rag/v1/*`, `/api/financial-rag/v1/*` | FinancialRAGService |
| Accounting / NAV | `/api/accounting/*` | AccountingService |
| ETL pipeline | `/api/etl/*` | ETLPipelineService |
| News crawler | `/api/news/v1/*` | NewsCrawlerService |

Configuration: `gateway/appsettings.json`. Docker overlay: `docker-compose.gateway.yml`.

### B. Investor Management Module

**Location:** `modules/InvestorManagement/`  
**Services:** `modules/InvestorManagement/services/` (11 microservices)

| Service | Style | Role |
|---------|-------|------|
| **IdentityService** | ABP | OpenIddict/OIDC, users, roles, specialist registration |
| **InvestorProfileService** | ABP | Investor profiles, bank accounts, dashboard preferences |
| **EkycService** | ABP | eKYC submission, document verification |
| **ComplianceService** | ABP | AML/PEP checks, breach handling, sentiment-shift consumer |
| **AuditService** | ABP | Audit logs and compliance trails |
| **FundBalanceService** | Minimal API | Balances, certificates, admin fund flows, NAV read APIs |
| **PaymentService** | Minimal API | Deposits/withdrawals (PayOS, Stripe), saga-style processing |
| **NotificationService** | Minimal API | Email/SMS/push, market-alert consumers |
| **MarketDataService** | Minimal API | Quotes, EOD bars, benchmarks, realtime metrics |
| **TradingService** | Minimal API | Orders, venues, rebalancing, valuation, liquidation |
| **VnStockService** | Minimal API | Vietnam market data adapter (vnstock integration) |

**Local infra:** `modules/InvestorManagement/docker-compose.yml` — PostgreSQL (pgvector), Redis, RabbitMQ, and optional `apps` profile for all .NET services.

### C. AI Intelligence Module

**Location:** `modules/AIIntelligence/services/`  
**Stack:** Python 3.11+ / FastAPI (5 services) + .NET ETL (1 service)

| Service | Purpose | Status |
|---------|---------|--------|
| **SentimentAnalysisService** | FinBERT sentiment on news/text; ticker history | Core API + admin widgets |
| **FinancialRAGService** | PDF ingestion, pgvector retrieval, fund document Q&A | Active; production hardening |
| **PredictiveAnalyticsService** | Cash-flow forecast & liquidity alerts from fund flows | MVP + admin flows UI |
| **PriceForecastingService** | Ensemble price forecasting (LSTM/Transformer/Prophet) | Implemented (UC1) |
| **NewsCrawlerService** | Financial news collection (VNE and providers) | Operational |
| **ETLPipelineService** | Extract/transform/load for ML feature stores | Operational |

Module guide: [modules/AIIntelligence/README.md](modules/AIIntelligence/README.md)

### D. Accounting Module

**Location:** `modules/Accounting/services/AccountingService/`  
**Stack:** .NET 10, ABP Framework, PostgreSQL

- **AccountingService** — NAV calculation, fund/share-class entities, holdings sync with Trading/MarketData DBs, scheduled **NavAutoCalculationWorker** (default 17:00).
- **Deploy:** `modules/Accounting/docker-compose.yml` (joins `sfms-network`) or `docker-compose.vps.yml` for standalone VPS.
- **API:** `/api/accounting/nav/*` (via gateway).

See [docs/implementation_plan_nav_auto.md](docs/implementation_plan_nav_auto.md) and [docs/business/nav_auto.md](docs/business/nav_auto.md).

### E. Frontend (Single Application)

**Location:** `smartfund-frontend/`  
**Stack:** Next.js 16, React 19, TypeScript, Tailwind CSS 4, Ant Design 5, next-intl, NextAuth (OIDC), TanStack Query

| Route group | Audience | Examples |
|-------------|----------|----------|
| `(public)` / `[locale]` | Marketing, i18n landing | Localized public pages |
| `(auth)` | Sign-in / registration | OIDC via IdentityService |
| `(protected)` | Investors | Dashboard, eKYC, deposit, certificates, sentiment |
| `(admin)/admin` | Fund ops & compliance | Funds, orders, accounting, risk, AI, audit, wallets, liquidation |

All business APIs use `NEXT_PUBLIC_API_URL` (gateway). Auth authority: `NEXT_PUBLIC_AUTH_AUTHORITY` (Identity or gateway). See [smartfund-frontend/README.md](smartfund-frontend/README.md).

---

## 3. Directory Guide

| Path | Description |
|------|-------------|
| `gateway/` | YARP API Gateway |
| `modules/InvestorManagement/` | Investor, payment, market, trading microservices + shared Docker infra |
| `modules/AIIntelligence/` | Python AI services + ETL |
| `modules/Accounting/` | NAV / accounting microservice + VPS compose |
| `smartfund-frontend/` | Next.js web app (investor + admin) |
| `docs/` | Architecture, business specs, deployment, thesis chapters |
| `docker-compose.gateway.yml` | Gateway-only compose (external `sfms-network`) |
| `.claude/rules/` | Agent coding standards and service development guide |

**Legacy note:** The original ABP modular monolith (`SmartFundManagementSystemApplication` / `src/`) and `nextapp/` are retired. All backend logic lives under `modules/`; all UI lives in `smartfund-frontend/`.

---

## 4. Technology Stack & Standards

### Backend (.NET)

| Area | Choice |
|------|--------|
| Framework | ABP 10 / ASP.NET Core Minimal APIs |
| Runtime | .NET 10 |
| Data | PostgreSQL (database-per-service), Dapper or EF Core |
| Messaging | RabbitMQ (MassTransit / ABP distributed events) |
| Cache | Redis |
| API docs | OpenAPI / Swagger |

### AI Services (Python + ETL)

| Area | Choice |
|------|--------|
| API | FastAPI |
| ML/NLP | Transformers, PyTorch, scikit-learn, LangChain (RAG) |
| Vectors | PostgreSQL + pgvector |
| Jobs | Celery + Redis (sentiment); background workers elsewhere |

### Frontend

| Area | Choice |
|------|--------|
| Framework | Next.js 16 App Router |
| UI | Ant Design 5, Tailwind CSS 4, Lucide icons |
| i18n | next-intl (`[locale]` routes) |
| Data fetching | TanStack Query, SWR |
| Auth | NextAuth.js + OpenIddict (ABP Identity) |

### Infrastructure

| Area | Choice |
|------|--------|
| Containers | Docker, Compose profiles (`apps`, `sfms-network`) |
| DB image | `pgvector/pgvector:pg14` |
| Observability | OpenTelemetry, Serilog (gateway) |
| Deploy docs | [docs/deploys/docker_deploy.md](docs/deploys/docker_deploy.md) |

---

## 5. Key Documentation Links

### General

- [Project Overview](docs/project_overview.md) — Business context and module summary
- [Authentication & Data Flow](docs/AUTHENTICATION_DATA_FLOW.md) — OIDC and JWT through the gateway
- [Run All Services](modules/README-RUN-ALL.md) — Local startup scripts

### Backend

- [Service Development Guide](modules/InvestorManagement/docs/technical/SERVICE_DEVELOPMENT_GUIDE.md) — **Read before backend work**
- [NAV Auto-Calculation Plan](docs/implementation_plan_nav_auto.md)
- [UC1 NAV Completion](docs/tech/UC1_IMPLEMENTATION_COMPLETION.md) — Accounting/NAV status

### AI Intelligence

- [AIIntelligence README](modules/AIIntelligence/README.md)
- [Admin AI Integration Progress](docs/AI_INTELLIGENCE_ADMIN_PROGRESS.md)
- [Sentiment Architecture](docs/SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md)

### Frontend

- [Frontend README](smartfund-frontend/README.md)
- [Micro-frontend Plan](docs/micro-frontend_architecture_plan.md) — Historical; current app is single-repo `smartfund-frontend`

### Portfolio & Trading

- [Portfolio management](docs/business/portfolio_management.md)
- [Market data contracts](docs/MARKET_DATA_INTEGRATION_CONTRACTS.md)

---

## 6. Development Status

### Completed / Operational

- Microservices migration (no monolith runtime)
- InvestorManagement: all 11 services scaffolded with substantial feature implementation
- Trading, MarketData, VnStock, Payment (PayOS), Notification event consumers
- YARP gateway with OIDC passthrough and versioned API transforms
- AI: Sentiment, Predictive Analytics MVP, Price Forecasting (UC1), News Crawler, ETL
- Financial RAG: document upload, async ingestion, query API
- AccountingService: NAV APIs, auto-calculation worker, Docker/VPS compose
- Frontend: investor portal, admin console (funds, orders, accounting, risk, AI, audit, liquidation, i18n)

### In Progress

- Financial RAG production hardening (tenant isolation, monitoring)
- Multi-tenancy across ABP entities and Python middleware
- Portfolio rebalancing and advanced risk dashboards
- End-to-end test coverage and CI hardening
- Gateway cluster addresses for hybrid local/VPS deploys

### Planned

- Mobile client (React Native)
- Advanced risk models and automated compliance playbooks
- Blockchain audit trail (research)
- Broader locale coverage beyond current next-intl setup

---

## 7. Multi-Tenancy

Multi-tenancy is partially adopted. ABP services can use `IMultiTenant`; Python AI routes accept `tenant_id` where implemented. Cross-service tenant propagation is not complete.

Details: [evaluation-summary.md](evaluation-summary.md)

---

## 8. Getting Started

### Prerequisites

- .NET 10 SDK  
- Node.js 22+ and **bun** or pnpm  
- Python 3.11+ (AI services)  
- Docker & Docker Compose  

### Quick Start

1. **Infrastructure and .NET services**

   ```bash
   cd modules/InvestorManagement
   docker compose up -d                    # postgres, redis, rabbitmq
   docker compose --profile apps up -d     # all investor-management apps
   ```

2. **Gateway**

   ```bash
   docker compose -f docker-compose.gateway.yml up -d
   ```

3. **Accounting** (optional; requires `sfms-network`)

   ```bash
   cd modules/Accounting
   cp .env.example .env
   docker compose up -d
   ```

4. **AI services** — see [modules/README-RUN-ALL.md](modules/README-RUN-ALL.md) or per-service README; Poetry/`uvicorn` per Python service.

5. **Frontend**

   ```bash
   cd smartfund-frontend
   bun install
   bun dev
   ```

   App: `http://localhost:3000` · Gateway: `http://localhost:5000`

---

*For a narrative overview aimed at stakeholders, see [docs/project_overview.md](docs/project_overview.md).*
