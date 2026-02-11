# Smart Fund Management System (SFMS) - Project Index

**Last Updated:** February 11, 2026
**Status:** Active Development

---

## 1. Project Overview

SFMS is a hybrid modular monolith/microservices solution for fund management. It leverages **ABP Framework (.NET 10)** for the backend and **Next.js 16 (Turborepo)** for the frontend.

### Key Goals
- **Investor Management**: eKYC, Profiling, Balances.
- **Portfolio Management**: NAV Calculation, Trading, Accounting.
- **Compliance & AI**: Automated risk limits, RAG-based financial analysis.

---

## 2. Architecture Map

The codebase is split into three main areas:

### A. Core Platform (Modolith)
**Location:** `src/`
**Stack:** ABP Framework, .NET 10
The foundational layer containing shared modules, the main HttpApi Host, and core domain logic that hasn't been split into microservices yet.
- **Host**: `SmartFundManagementSystemApplication.HttpApi.Host`
- **Migrator**: `SmartFundManagementSystemApplication.DbMigrator`

### B. Investor Management Module (Microservices)
**Location:** `modules/InvestorManagement/services/`
A specialized module broken down into microservices.
- **IdentityService** (ABP)
- **InvestorProfileService** (ABP)
- **EkycService** (ABP)
- **ComplianceService** (ABP)
- **AuditService** (ABP)
- **FundBalanceService** (Minimal API)
- **PaymentService** (Minimal API)
- **NotificationService** (Minimal API)

### C. AI Intelligence Module (Microservices) 🆕
**Location:** `modules/AIIntelligence/services/`
**Stack:** Python 3.11, FastAPI, ML/NLP libraries
AI-powered analytics and insights for intelligent fund management.
- **SentimentAnalysisService** (FastAPI) - 🚧 In Development
  - Analyzes market sentiment from financial news
  - Uses FinBERT (financial BERT model)
  - Real-time and historical sentiment tracking
- **FinancialRAGService** (FastAPI) - 📋 Planned
  - Retrieval-Augmented Generation for financial reports
  - Answer queries from PDF documents
- **PredictiveAnalyticsService** (FastAPI) - 📋 Planned
  - Forecasts cash flows and liquidity
  - Time-series predictions for subscriptions/redemptions

### D. Frontend (Monorepo)
**Location:** `smartfund-frontend/` (Previously `nextapp/`)
**Stack:** Next.js 16, React 19, Tailwind 4, Turborepo
- **Apps**:
    - `investor-portal`: For end-user investors.
    - `compliance-dashboard`: For admins and compliance officers.
    - `portfolio-management`: For fund managers.
- **Packages**: `ui-components`, `api-client`, `auth`, `types`.

---

## 3. Directory Guide

| Path | Description |
|------|-------------|
| `src/` | Core ABP Backend (Monolith Host). |
| `modules/InvestorManagement/` | Microservices for Investor Domain. |
| `modules/AIIntelligence/` | 🆕 **AI Services** (Sentiment, RAG, Predictive Analytics). |
| `smartfund-frontend/` | Frontend Monorepo (Turborepo). |
| `nextapp/` | **[DEPRECATED]** Legacy Frontend (Reference only). |
| `docs/` | Project documentation. |
| `.claude/rules/` | Agent behavior rules and coding standards. |

---

## 4. Technology Stack & Standards

### Backend (.NET Services)
- **Framework**: ABP Framework 10.0
- **Language**: C# (.NET 10)
- **Database**: PostgreSQL (Service-per-DB pattern)
- **Messaging**: RabbitMQ
- **API Spec**: OpenAPI (Swagger)

### AI Services (Python) 🆕
- **Framework**: FastAPI
- **Language**: Python 3.11+
- **ML/NLP**: Transformers, PyTorch, scikit-learn
- **Database**: PostgreSQL + pgvector
- **Cache**: Redis
- **Task Queue**: Celery

### Frontend
- **Framework**: Next.js 16 (App Router)
- **Language**: TypeScript 5
- **Styling**: Tailwind CSS 4, Radix UI
- **State**: React Query
- **Build**: Turborepo, pnpm

---

## 5. Key Documentation Links

### General
- [Project Overview](docs/project_overview.txt) - High-level project description
- [Frontend Architecture](docs/micro-frontend_architecture_plan.md) - Monorepo structure

### Backend Development
- [Service Development Guide](.claude/rules/SERVICE_DEVELOPMENT_GUIDE.md) - **READ BEFORE BACKEND WORK**
- [Authentication & Data Flow](docs/AUTHENTICATION_DATA_FLOW.md) - OAuth2/OIDC flow

### AI Intelligence Module 🆕
- [Sentiment Analysis - Architecture](docs/SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md) - Complete technical specification (70+ pages)
- [Sentiment Analysis - Summary](docs/SENTIMENT_ANALYSIS_SUMMARY.md) - Executive summary
- [AIIntelligence Module README](modules/AIIntelligence/README.md) - Module overview
- [Sentiment Analysis - Quick Start](modules/AIIntelligence/QUICKSTART.md) - Implementation guide
