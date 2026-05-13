# Smart Fund Management System (SFMS) - Project Index

**Last Updated:** May 13, 2026
**Status:** Active Development

---

## 1. Project Overview

SFMS is a comprehensive microservices solution for fund management. It leverages **ABP Framework (.NET 10)** for the backend services, **Python (FastAPI)** for AI intelligence, and **Next.js 16** for the frontend.

### Key Goals

- **Investor Management**: eKYC, Profiling, Balances.
- **Portfolio Management**: NAV Calculation, Trading, Accounting.
- **Compliance & AI**: Automated risk limits, RAG-based financial analysis, Predictive Analytics, and Price Forecasting.

---

## 2. Architecture Map

The codebase is split into specific microservices and functional modules:

### A. Unified API Gateway

**Location:** `gateway/`
A single entry point for all services, providing routing, rate limiting, authentication, and observability.

- **Features**:
  - Request/response transformation
  - Load balancing
  - Circuit breaker patterns
  - OpenTelemetry integration
  - Centralized rate limiting
  - CORS support
  - JWT authentication
  - HTTPS support with development certificate
- **Service Routes**:
  - Identity Service: `/api/identity/*`
  - Investor Profile: `/api/investor-profile/*`
  - eKYC Service: `/api/ekyc/*`
  - Audit Service: `/api/audit/*`
  - Fund Balance: `/api/fund-balance/*`
  - Payment Service: `/api/payment/*`
  - Notification Service: `/api/notification/*` and `/api/notifications/*`
  - Market Data: `/api/market-data/*`
  - Trading Service: `/api/trading/*`
  - Sentiment Analysis: `/api/sentiment/*`
  - Predictive Analytics: `/api/predictive/*`
  - Price Forecasting: `/api/forecast/*`
  - Financial RAG: `/api/rag/v1/*` and `/api/financial-rag/v1/*`
  - Accounting Service: `/api/accounting/*`
- **Access Points**:
  - HTTPS: `https://localhost:5000`
  - HTTP: `http://localhost:5001`

### B. Investor Management Module (Microservices)

**Location:** `modules/InvestorManagement/services/`
A specialized module containing .NET microservices for core operations.

- **IdentityService** (ABP) - User authentication and authorization
- **InvestorProfileService** (ABP) - Investor profile management
- **EkycService** (ABP) - Electronic Know Your Customer verification
- **ComplianceService** (ABP) - Regulatory compliance monitoring
- **AuditService** (ABP) - Activity logging and auditing
- **FundBalanceService** (Minimal API) - Fund balance tracking
- **PaymentService** (Minimal API) - Payment processing
- **NotificationService** (Minimal API) - Email and push notifications
- **MarketDataService** (Minimal API) - Real-time market data integration
- **TradingService** (Minimal API) - Buy/sell order execution
- **VnStockService** (Minimal API) - Vietnam stock market data integration

### C. AI Intelligence Module (Microservices) 🚀

**Location:** `modules/AIIntelligence/services/`
**Stack:** Python 3.11, FastAPI, ML/NLP libraries
AI-powered analytics, insights, and data processing for intelligent fund management.

- **SentimentAnalysisService** (FastAPI) - Analyzes market sentiment from financial news.
- **PredictiveAnalyticsService** (FastAPI) - Forecasts cash flows and liquidity.
- **PriceForecastingService** (FastAPI) - Asset price forecasting and predictions.
- **FinancialRAGService** (FastAPI) - Retrieval-Augmented Generation for financial reports.
- **NewsCrawlerService** (FastAPI) - Collects and aggregates financial news data.
- **ETLPipelineService** (FastAPI) - Data extraction, transformation, and loading for ML models.

### D. Accounting Module (Microservice)

**Location:** `modules/Accounting/services/`
**Stack:** .NET 10, ABP Framework, PostgreSQL
Automated NAV calculation, fund accounting, and valuation.

- **AccountingService** (ABP) - Computes Net Asset Value (NAV) per share for each fund daily.

### E. Frontend (Single Application)

**Location:** `smartfund-frontend/`
**Stack:** Next.js 16, React 19, Tailwind CSS, TypeScript

- **Structure**: Single application with role-based routing
- **Public Pages**: Marketing and authentication pages
- **Investor Dashboard**: Portfolio management for individual investors
- **Admin Portal**: Administration, compliance, and fund management
- **Authentication**: NextAuth.js with OAuth2/OIDC integration

---

## 3. Directory Guide

| Path                          | Description                                                                |
| ----------------------------- | -------------------------------------------------------------------------- |
| `gateway/`                    | Unified API Gateway.                                                       |
| `modules/InvestorManagement/` | Microservices for Investor Domain.                                         |
| `modules/AIIntelligence/`     | **AI Services** (Sentiment, Predictive Analytics, Forecasting, RAG, etc.). |
| `modules/Accounting/`         | Microservice for Fund Accounting.                                          |
| `smartfund-frontend/`         | Frontend Application (Next.js 16).                                         |
| `docs/`                       | Project documentation.                                                     |
| `.claude/rules/`              | Agent behavior rules and coding standards.                                 |

**Note:** The modular monolith (`src/`) has been fully transitioned into microservices within `modules/`. The `nextapp/` directory has been fully deprecated and removed. All frontend code is now in `smartfund-frontend/`.

---

## 4. Technology Stack & Standards

### Backend (.NET Services)

- **Framework**: ABP Framework 10.0 / ASP.NET Core Minimal APIs
- **Language**: C# (.NET 10)
- **Database**: PostgreSQL (Service-per-DB pattern)
- **Messaging**: RabbitMQ for inter-service communication
- **API Spec**: OpenAPI (Swagger) with automatic documentation

### AI Services (Python)

- **Framework**: FastAPI
- **Language**: Python 3.11+
- **ML/NLP**: Transformers, PyTorch, scikit-learn, pandas
- **Database**: PostgreSQL + pgvector for vector embeddings
- **Cache**: Redis for real-time data caching
- **Task Queue**: Celery for background processing

### Frontend

- **Framework**: Next.js 16 (App Router)
- **Language**: TypeScript 5
- **Styling**: Tailwind CSS 4, custom CSS variables
- **State Management**: React Query (TanStack Query) for server state
- **UI Components**: Radix UI primitives, Lucide React icons
- **Authentication**: NextAuth.js with custom session management

### Infrastructure

- **Containerization**: Docker for service packaging
- **Orchestration**: Docker Compose for local development
- **Database**: PostgreSQL with pgvector extension
- **Cache**: Redis for session and market data caching
- **Message Broker**: RabbitMQ for event-driven architecture

---

## 5. Key Documentation Links

### General

- [Project Overview](docs/project_overview.md) - High-level project description and goals
- [Frontend Architecture](docs/micro-frontend_architecture_plan.md) - Application structure and routing

### Backend Development

- [Service Development Guide](.claude/rules/SERVICE_DEVELOPMENT_GUIDE.md) - **READ BEFORE BACKEND WORK**
- [Authentication & Data Flow](docs/AUTHENTICATION_DATA_FLOW.md) - OAuth2/OIDC flow and security
- [NAV Auto-Calculation Implementation Plan](docs/implementation_plan_nav_auto.md) - Detailed plan for UC1 (Automated NAV Calculation)

### AI Intelligence Module

- [Sentiment Analysis - Architecture](docs/SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md) - Complete technical specification
- [Sentiment Analysis - Summary](docs/SENTIMENT_ANALYSIS_SUMMARY.md) - Executive summary
- [AIIntelligence Module README](modules/AIIntelligence/README.md) - Module overview and setup

### Frontend Development

- [Frontend README](smartfund-frontend/README.md) - Setup and development guide
- [API Client Documentation](smartfund-frontend/src/lib/api/README.md) - API integration patterns

---

## 6. Development Status

### ✅ Completed

- Full transition from Modular Monolith to Microservices
- Investor management microservices (Identity, Profile, Ekyc, Compliance, Audit, Balance, Payment, Notification, Market Data, Trading, VnStock)
- Unified API Gateway integration
- AI Intelligence modules (Sentiment, Predictive Analytics, Price Forecasting, News Crawler, ETL Pipeline)
- Frontend authentication and session management
- Public marketing website with AI feature highlights

### 🚧 In Progress

- Advanced Financial RAG Service implementation
- Enhanced compliance monitoring
- Real-time trading dashboard
- Advanced portfolio analytics
- Multi-tenancy support across all microservices

### 📋 Planned

- Mobile application (React Native)
- Advanced risk modeling
- Blockchain integration for transparency
- Multi-language support

---

## 7. Multi-Tenancy Implementation Status

### Current State

The SFMS system is in the process of implementing multi-tenancy support across all services. A detailed evaluation has been completed and is available in [evaluation-summary.md](evaluation-summary.md).

**Key Findings:**

- ✅ ABP Framework provides built-in multi-tenancy capabilities
- ✅ InvestorProfileService repository interface updated for tenant-awareness
- ⚠️ Entity implementations need `IMultiTenant` interface
- ⚠️ Python AI services require tenant resolution middleware
- ⚠️ Cross-service tenant propagation not yet implemented

**Next Steps:**

1. Update domain entities to implement `IMultiTenant`
2. Fix application services to use tenant-aware repository methods
3. Implement tenant resolution in Python services
4. Add tenant context to inter-service communication

For complete details, see the [Multi-Tenancy Evaluation Summary](evaluation-summary.md).

## 8. Getting Started

### Prerequisites

- .NET 10 SDK
- Node.js 20+ and pnpm / bun
- Python 3.11+
- Docker and Docker Compose
- PostgreSQL 15+ with pgvector
- Redis 7+

### Quick Start

1. Clone the repository
2. Run `docker-compose.gateway.yml` and other infra stacks as needed. (See `modules/README-RUN-ALL.md`)
3. Follow service-specific README files for individual components

### Running the Frontend

```bash
cd smartfund-frontend
bun install  # or pnpm install
bun dev      # or pnpm dev
```

The application will be available at `http://localhost:3000`
