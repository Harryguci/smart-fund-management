# Project Overview: Smart Fund Management System (SFMS)

The **Smart Fund Management System (SFMS)** is a web platform for fund management companies and their investors. It automates operational workflows—onboarding, payments, portfolio tracking, NAV accounting—and augments decisions with AI services for sentiment, forecasting, and document intelligence.

**Repository index:** [index.md](../index.md)  
**Last updated:** May 17, 2026

---

## System Context

SFMS is built as **independent microservices** behind one **API Gateway**. A single **Next.js** application serves both the investor portal and the internal admin console. Shared infrastructure (PostgreSQL, Redis, RabbitMQ) supports event-driven integration between domains.

```mermaid
flowchart LR
    User((Users))
    Admin((Fund staff))
    User --> FE[Next.js frontend]
    Admin --> FE
    FE --> GW[API Gateway]
    GW --> INV[Investor & trading services]
    GW --> AI[AI services]
    GW --> ACC[Accounting]
    INV --> DB[(PostgreSQL)]
    AI --> DB
    ACC --> DB
    INV --> MQ[RabbitMQ]
    AI --> MQ
```

---

## Core Functional Modules

### Investor Management

End-to-end investor lifecycle:

- **Identity & access** — OpenIddict/OIDC, roles (investor, finance specialist, admin).
- **Profiles & eKYC** — Registration, document verification, bank accounts.
- **Compliance & audit** — AML/PEP screening, immutable audit trails.
- **Wallets & payments** — Deposits and withdrawals (e.g. PayOS), balance and certificate positions.
- **Notifications** — Multi-channel alerts driven by domain events.

### Portfolio, Market Data & Trading

Investment operations for fund portfolios:

- **Market data** — Quotes, end-of-day bars, benchmarks, realtime metrics; Vietnam equity support via **VnStockService**.
- **Trading** — Order placement, venue adapters, settlement monitoring, portfolio valuation.
- **Rebalancing & liquidation** — Admin workflows for portfolio adjustments and tax-lot liquidation (admin UI under `admin/orders`, `admin/liquidation`).

### NAV Calculation & Accounting

Fund-level accounting in the dedicated **Accounting** module:

- Daily **Net Asset Value (NAV)** per share class from holdings, market prices, and liabilities.
- Integration with **MarketData** and **Trading** databases for prices and positions.
- **Automated NAV run** via background worker (configurable schedule, default 17:00).
- Admin and API access at `/api/accounting/*` through the gateway.

Business context: [nav_auto.md](business/nav_auto.md) · Implementation: [implementation_plan_nav_auto.md](implementation_plan_nav_auto.md)

### AI Intelligence

Six services under `modules/AIIntelligence/`:

| Capability | Service | User value |
|------------|---------|------------|
| **Sentiment analysis** | SentimentAnalysisService | Market mood from news (FinBERT); admin dashboard widgets |
| **Financial RAG** | FinancialRAGService | Q&A over uploaded fund PDFs with citations |
| **Predictive analytics** | PredictiveAnalyticsService | Subscription/redemption flow forecasts and liquidity alerts |
| **Price forecasting** | PriceForecastingService | Asset price scenarios (ensemble ML) |
| **News ingestion** | NewsCrawlerService | Continuous news feed for sentiment and ETL |
| **Data pipeline** | ETLPipelineService | Feature extraction and loading for downstream models |

Admin-facing AI features are integrated in the frontend (`admin/ai`, `admin/ai-reports`, `admin/funds`, `admin/flows`, `admin/risk`). Progress tracker: [AI_INTELLIGENCE_ADMIN_PROGRESS.md](AI_INTELLIGENCE_ADMIN_PROGRESS.md).

### Administration & Compliance

Central admin portal (`smartfund-frontend` route group `(admin)/admin`):

- Investor and IAM management  
- Fund configuration, flows, wallets, payments  
- Risk, audit, accounting, market monitoring  
- AI tools and operational reports  

Role-based access is enforced at the gateway (JWT) and in service policies (e.g. finance-admin on analytics and RAG routes).

---

## Technical Architecture

### Layers

| Layer | Technology | Responsibility |
|-------|------------|----------------|
| **Presentation** | Next.js 16, React 19, Ant Design, Tailwind CSS 4, next-intl | Investor and admin UX; OIDC session via NextAuth |
| **Edge** | YARP API Gateway (.NET 10) | Routing, auth, rate limits, CORS |
| **Domain services** | ABP Framework + Minimal APIs (.NET 10) | Business rules, persistence, integration events |
| **AI services** | FastAPI (Python 3.11+) + .NET ETL | ML inference, RAG, batch pipelines |
| **Data** | PostgreSQL (per service), pgvector, Redis | Transactional data, vectors, cache |
| **Messaging** | RabbitMQ | Async integration between services |

### Service Inventory (18 backend services)

**InvestorManagement (11):** Identity, InvestorProfile, Ekyc, Compliance, Audit, FundBalance, Payment, Notification, MarketData, Trading, VnStock.

**AIIntelligence (6):** SentimentAnalysis, FinancialRAG, PredictiveAnalytics, PriceForecasting, NewsCrawler, ETLPipeline.

**Accounting (1):** AccountingService.

All external HTTP traffic from the frontend targets the **gateway** (`NEXT_PUBLIC_API_URL`). Authentication uses **IdentityService** (directly or via gateway `/connect/*`).

### Data & Integration Patterns

- **Database per service** — Isolated PostgreSQL databases; cross-domain reads via HTTP APIs or read-only connection strings where explicitly configured (e.g. Accounting → trading/market_data).
- **Events** — RabbitMQ for registration, payments, sentiment shifts, market alerts, and audit fan-out.
- **Caching** — Redis for sessions, NAV snapshots, idempotency, and rate limiting.
- **API contract** — OpenAPI on .NET services; FastAPI auto-docs on Python services.

### Deployment Topology

Typical local or VPS layout:

1. `modules/InvestorManagement/docker-compose.yml` — shared infra + .NET apps on `sfms-network`
2. `docker-compose.gateway.yml` — API gateway
3. `modules/Accounting/docker-compose.yml` — accounting service attached to the same network
4. `modules/Accounting/docker-compose.vps.yml` — all-in-one accounting stack for remote hosts
5. AI services — per-service Docker or `modules/README-RUN-ALL.md` scripts
6. `smartfund-frontend` — Node container or `bun dev` locally

See [deploys/docker_deploy.md](deploys/docker_deploy.md) for production notes.

---

## Frontend Application

One repository, **role-based route groups** (not separate deployable micro-frontends):

| Segment | Path pattern | Users |
|---------|--------------|-------|
| Public / marketing | `(public)`, `[locale]` | Anonymous visitors |
| Authentication | `(auth)` | Login, registration |
| Investor portal | `(protected)` | End investors |
| Admin console | `(admin)/admin/*` | Fund operations staff |

**Stack highlights:** TypeScript, TanStack Query, React Hook Form + Zod, Recharts for analytics, Vitest for unit tests.

A historical proposal to split into a Turborepo monorepo is documented in [micro-frontend_architecture_plan.md](micro-frontend_architecture_plan.md); the **current production path** is the unified `smartfund-frontend` app.

---

## Current Development Status

### Operational

- Full microservices layout under `modules/` (monolith retired)
- Gateway routing for identity, investor, fund, payment, market, trading, AI, and accounting APIs
- Investor onboarding, payments, market data, and trading flows with admin screens
- AI: sentiment (admin-integrated), predictive analytics MVP, price forecasting UC1, news crawler, ETL
- Financial RAG: upload, ingest, and query APIs
- Accounting: NAV calculation API and scheduled auto-run
- Localized public site and Vietnamese market (VnStock) integration

### In Progress

- RAG hardening (security, observability, portfolio-context assistant)
- Platform-wide multi-tenancy
- Expanded automated testing and deployment automation
- Advanced portfolio risk and compliance automation

### Planned

- Mobile application  
- Deeper AI-driven investment recommendations  
- Optional blockchain transparency layer  
- Extended internationalization  

---

## Expected Outcomes

- An integrated fund-management platform covering investors, portfolios, accounting, and AI-assisted analysis.
- Reliable daily NAV processing with auditable calculation detail.
- Sub-second to low-second API responses on hot paths (balances, quotes) via caching and Minimal API services.
- A cohesive admin and investor experience from one frontend codebase.
- Security aligned with financial software practice: OIDC, JWT at the gateway, service-level authorization, audit logging, and segregated databases.

---

## Related Documentation

| Topic | Document |
|-------|----------|
| Full architecture index | [../index.md](../index.md) |
| Auth flow | [AUTHENTICATION_DATA_FLOW.md](AUTHENTICATION_DATA_FLOW.md) |
| AI module | [../modules/AIIntelligence/README.md](../modules/AIIntelligence/README.md) |
| Run locally | [../modules/README-RUN-ALL.md](../modules/README-RUN-ALL.md) |
| Multi-tenancy evaluation | [../evaluation-summary.md](../evaluation-summary.md) |
| Portfolio domain | [business/portfolio_management.md](business/portfolio_management.md) |
