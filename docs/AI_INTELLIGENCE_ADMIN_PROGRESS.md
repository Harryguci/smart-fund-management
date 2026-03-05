# AI Intelligence – Admin Integration Progress

**Last updated**: March 2026  
**Scope**: Plan A – Productionize SentimentAnalysisService for finance admins.

---

## Process overview

1. **Backend**: Harden SentimentAnalysisService (auth, gateway routing).
2. **Gateway**: Expose sentiment APIs through YARP with JWT and optional role policy.
3. **Frontend**: Embed sentiment widgets in admin dashboard, funds, and flows pages.

---

## Completed (Plan A)

### Backend – SentimentAnalysisService

| Item | Status | Notes |
|------|--------|------|
| Finance-admin auth | Done | `app/core/security.py`: `UserContext`, `get_current_user`, `require_finance_admin` (roles: FinanceSpecialist, Backoffice, Admin). |
| Protected endpoints | Done | analyze-text, batch, ticker, history, jobs require `require_finance_admin`. |
| JWT handling | Done | Bearer token decoded for claims; gateway performs full JWT validation. |

### Gateway – YARP

| Item | Status | Notes |
|------|--------|------|
| Sentiment route | Done | `sentiment-v1-route`: `/api/sentiment/v1/{**catch-all}` → sentiment-cluster. |
| Path transform | Done | Incoming path rewritten to `/api/v1/{**catch-all}` for FastAPI prefix. |
| Auth policy | Done | `RequireAuthenticated` on sentiment route. |
| Clusters | Done | Dev: localhost:8000; base/prod: sentiment-service:8000. |

### Admin frontend

| Page | Widget | Status |
|------|--------|--------|
| Admin dashboard | MarketSentimentPulse (e.g. AAPL) | Done |
| Admin Funds | MarketSentimentPulse for selected fund | Done (ticker = fundId) |
| Admin Flows | MarketSentimentPulse in sidebar | Done (ticker = fundId or AAPL) |

---

## Reference – key files

- **Sentiment auth**: `modules/AIIntelligence/services/SentimentAnalysisService/app/core/security.py`
- **Sentiment endpoints**: `modules/AIIntelligence/services/SentimentAnalysisService/app/api/v1/endpoints/sentiment.py`, `jobs.py`
- **Sentiment events**: `modules/AIIntelligence/services/SentimentAnalysisService/app/integrations/rabbitmq.py`, `app/workers/tasks_alerts.py`
- **PredictiveAnalyticsService**: `modules/AIIntelligence/services/PredictiveAnalyticsService/app/main.py`, `app/api/v1/endpoints/flows.py`, `app/services/flows_client.py`
- **FinancialRAGService**: `modules/AIIntelligence/services/FinancialRAGService/app/main.py`, `app/api/v1/endpoints/rag.py`
- **Gateway config**: `modules/InvestorManagement/gateway/ApiGateway/appsettings.json` (and Development/Production)
- **ComplianceService consumer**: `modules/InvestorManagement/services/ComplianceService/src/ComplianceService.Api/Consumers/SentimentShiftDetectedConsumer.cs`, `Contracts/SentimentShiftDetectedEvent.cs`
- **NotificationService contract**: `modules/InvestorManagement/services/NotificationService/README.md` (event contract: sentiment.shift_detected)
- **Admin UI**: `smartfund-frontend/src/app/(admin)/admin/page.tsx`, `funds/page.tsx`, `flows/page.tsx`, `risk/page.tsx`
- **Sentiment client/hooks**: `smartfund-frontend/src/lib/api/sentiment.ts`, `src/features/sentiment/queries/`, `src/features/admin-ops/components/market-sentiment-pulse.tsx`

---

## Next steps (from Plan A)

| Step | Effort | Impact | Dependencies |
|------|--------|--------|--------------|
| Use `FinanceAdminOnly` on sentiment route at gateway | **Low** (config only) | Consistency with other admin APIs; defense in depth | None |
| **Risk page: sentiment for selected breach** | **Low** (one component) | **High** – analysts see sentiment next to breach detail when deciding actions | None; reuse existing API & `MarketSentimentPulse` |
| RabbitMQ: sentiment shift events + Notification/Compliance consumers | **Medium–high** | Proactive alerts; compliance/audit trail | RabbitMQ wired in Python; consumers in .NET |
| Plan B: PredictiveAnalyticsService | High (new service) | High (different capability) | Plan A complete; flows data |
| Plan C: FinancialRAGService | High (new service) | High (different capability) | Plan A complete |

### Recommended order (optimized for Plan A)

1. **FinanceAdminOnly on sentiment route** – One-line change in gateway config; aligns sentiment with `/api/admin/*` role policy. Do first for a quick, low-risk win.
2. **Risk page sentiment context** – Add `MarketSentimentPulse` (or a compact sentiment badge) to the breach-detail section on the Risk page, keyed by `selectedBreach.fundId` as ticker. Reuses existing sentiment API and components; no new backend. Highest UX payoff per hour for finance admins reviewing breaches.
3. **RabbitMQ events** – Do after the above when you want proactive alerts and cross-service wiring; requires event schema, publisher in SentimentAnalysisService, and consumers in NotificationService/ComplianceService.
4. **Plan B / Plan C** – Separate initiatives; start once Plan A is closed or in parallel if capacity allows.

**Summary**: The most optimized single move for Plan A is **Risk page sentiment** (best impact/effort). The fastest move is **FinanceAdminOnly** (minutes). Do both in that order to finish Plan A strong before RabbitMQ or Plan B.

- [x] Use `FinanceAdminOnly` on sentiment route at gateway.
- [x] Risk page: Add sentiment context for selected breach (e.g. `MarketSentimentPulse` keyed by `fundId`).
- [x] RabbitMQ: Publish sentiment shift events; wire NotificationService/ComplianceService.
- [x] Plan B: PredictiveAnalyticsService (flows forecast, liquidity alerts) and admin UI.
- [x] Plan C: FinancialRAGService and admin document Q&A.

### FinancialRAGService (Plan C – completed)

- **Service**: [modules/AIIntelligence/services/FinancialRAGService/](modules/AIIntelligence/services/FinancialRAGService/) – FastAPI on port 8001. Endpoints: `GET /api/v1/funds/{fundId}/documents`, `POST /api/v1/funds/{fundId}/query` (gateway exposes them under `/api/rag/v1/funds/...`).
- **MVP behavior**: Documents endpoint returns `{ "documents": [] }`. Query endpoint returns placeholder answer ("No documents are indexed for this fund yet. Upload and index documents to enable Q&A."), `confidence: 0`, `sources: []`. No document storage or LLM in Phase 1.
- **Gateway**: `rag-v1-route` → `rag-cluster` (FinanceAdminOnly); path transform to `/api/v1/{**catch-all}`. Dev: localhost:8001; prod: financial-rag-service:8001.
- **Admin UI**: No code changes; FundRagPanel (Funds page) and useFundRagQuery (Risk page) already call the RAG API.

### PredictiveAnalyticsService (Plan B – completed)

- **Service**: [modules/AIIntelligence/services/PredictiveAnalyticsService/](modules/AIIntelligence/services/PredictiveAnalyticsService/) – FastAPI on port 8002. Endpoints: `GET /api/v1/flows/forecast?fundId=&horizonDays=`, `GET /api/v1/flows/liquidity-alerts?fundId=` (gateway exposes them as `/api/analytics/v1/flows/forecast` and `/api/analytics/v1/flows/liquidity-alerts`).
- **Data source**: Fetches historical flows from FundBalanceService (`FUND_BALANCE_SERVICE_URL` + `/api/admin/funds/flows`) with the incoming request’s Bearer token. Aggregates by day, computes mean daily net flow and simple p10/p90; liquidity alerts use recent 7-day mean and 7-day projected outflow thresholds.
- **Gateway**: `analytics-v1-route` → `analytics-cluster` (FinanceAdminOnly); path transform to `/api/v1/{**catch-all}`. Dev: localhost:8002; prod: predictive-analytics-service:8002.
- **Admin UI**: No code changes; flows page and dashboard already call the analytics API (useFlowsForecast, useLiquidityAlerts).

### RabbitMQ and consumers (completed)

- **SentimentAnalysisService**: Publisher in `app/integrations/rabbitmq.py` (aio-pika); publishes `sentiment.shift_detected` to exchange `SFMS.AIIntelligence` with routing key `sentiment.shift_detected.{ticker}`. Celery task `alerts.detect_sentiment_shifts` in `app/workers/tasks_alerts.py` computes recent vs baseline aggregates, detects shifts (threshold 0.3), and calls the publisher. No-op when `RABBITMQ_URL` is unset.
- **ComplianceService**: MassTransit.RabbitMQ consumer for `sentiment.shift_detected`; queue `compliance-sentiment-shifts` bound to `SFMS.AIIntelligence` with pattern `sentiment.shift_detected.#`. Consumes and logs events; can be extended for breach-context enrichment.
- **NotificationService**: Not implemented; event contract (exchange, routing key, payload schema) is documented in `modules/InvestorManagement/services/NotificationService/README.md` for future implementation.

---

## Related docs

- [Admin Backend APIs – Implementation Plan](admin-apis-backend-plan.md) – Section 6 (AI Intelligence for Admin).
- [Sentiment Analysis Summary](SENTIMENT_ANALYSIS_SUMMARY.md) – Research and architecture.
- [Sentiment Analysis Module Architecture](SENTIMENT_ANALYSIS_MODULE_ARCHITECTURE.md) – Detailed design.
- [Project Overview](project_overview.txt) – SFMS modules and AI goals.
