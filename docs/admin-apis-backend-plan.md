## Admin Backend APIs – Implementation Plan

This document captures the backend work needed to support the finance-specialist admin console.

**Current status (backend)**:
- FundBalanceService and ComplianceService expose `/api/admin/funds/*` and `/api/admin/compliance/*`; **AuditService** exposes `/api/audit/*` (stream and log) on net10 with JWT auth, finance roles, and Postgres-backed queries.
- ApiGateway applies `FinanceAdminOnly` to admin fund/compliance routes and to `/api/audit/*`; other paths use service-specific policies as configured.
- IdentityService seeds `FinanceSpecialist` and `Backoffice` roles (alongside `Admin`) and issues them in JWTs; gateway enforces these roles on admin endpoints.
- **AI (Sentiment)**: SentimentAnalysisService is exposed via YARP at `/api/sentiment/v1/*` with `RequireAuthenticated`; the Python service enforces `FinanceSpecialist` / `Backoffice` / `Admin` for sentiment and jobs endpoints. Admin frontend surfaces sentiment on dashboard, funds, and flows pages.
- Remaining work: harden cross-cutting concerns (standard error envelope, correlation-id logging) and add more thorough automated tests as described below.

### 1. Fund & Flows Admin APIs (FundBalanceService / PaymentService)

- **Fund summaries**
  - [x] Implement `GET /api/admin/funds/summary` in **FundBalanceService**:
    - Returns `FundSummary[]` matching `smartfund-frontend/src/lib/api/admin/types.ts`:
      - `fundId`, `name`, `currency`, `nav`, `navDate`, `aum`, `cashPercentage`, `investorCount`, `status`.

- **Net flows overview**
  - [x] Implement `GET /api/admin/funds/net-flows-overview` in **FundBalanceService** or **PaymentService**:
    - Returns `NetFlowsOverview` with:
      - `todayNetFlow`, `last7DaysNetFlow`, `totalSubscriptionsToday`, `totalRedemptionsToday`.

- **Flows listing**
  - [x] Implement `GET /api/admin/funds/flows`:
    - Query params: `fromDate`, `toDate`, `fundId`, `transactionType` (`subscription|redemption`), `channel`.
    - Returns `FundFlowEntry[]` (id, fundId, fundName, type, amount, currency, investorName, channel, createdAt).

- **Routing & auth**
  - [x] Wire these endpoints through YARP as `/api/admin/funds/*`.
  - [x] Enforce JWT auth and require finance/admin roles on all `/api/admin/funds/*` endpoints.

---

### 2. Compliance Admin APIs (ComplianceService)

- **Breaches listing**
  - [x] Implement `GET /api/admin/compliance/breaches` in **ComplianceService**:
    - Filters: `status`, `severity`, `fundId`, `ruleCode`.
    - Returns `ComplianceBreach[]` matching frontend types (rule, severity, status, metric/limit, currency, timestamps).

- **Actions on breaches**
  - [x] Implement `POST /api/admin/compliance/breaches/{breachId}/actions`:
    - Body: `ComplianceActionRequest`:
      - `{ action: "approve" | "reject" | "investigating"; comment: string }`.
    - Updates breach status, stores comment and user id, and emits appropriate domain/audit events.

- **Routing & auth**
  - [x] Expose endpoints as `/api/admin/compliance/*` through YARP.
  - [x] Restrict access to users with `FinanceSpecialist` / `Backoffice` (or equivalent) roles.

---

### 3. Audit Admin APIs (AuditService)

- **Audit stream**
  - [x] Implement `GET /api/audit/stream` in **AuditService** (routed at gateway as `/api/audit/*`):
    - Filters (all optional):
      - `fromDate`, `toDate`, `userId`, `action` (substring match), `entityType`, `entityId`.
    - Returns `AuditEntry[]`:
      - `id`, `timestamp`, `userId`, `userName`, `action`, `entityType`, `entityId`, `entityDisplay`, `result`.

- **Indexing & performance**
  - [x] Add DB indexes on:
    - `timestamp`, `userId`, `entityType`, `entityId`, `action` to support efficient filtering at admin scale.

- **Routing & auth**
  - [x] Route via YARP as `/api/audit/*` with `FinanceAdminOnly` at the gateway.
  - [x] Enforce finance/admin roles; consider more restrictive access for highly sensitive audit classes if needed.

---

### 4. Identity & Role Wiring for Admin APIs

- **IdentityService**
  - [x] Define and configure roles for finance users:
    - `FinanceSpecialist`, `Backoffice` (or similar).
  - [x] Ensure these roles are included in the `roles` claim in JWTs issued for the frontend.

- **Service-level authorization**
  - [x] On all `/api/admin/*` endpoints (funds, flows, compliance, audit):
    - Enforce role-based authorization (via the `FinanceAdminOnly` policy at the gateway and per-service authentication).

---

### 5. Cross-Cutting Concerns for Admin APIs

- **Error handling**
  - [ ] Standardize error responses (HTTP status, code, message) so the frontend `ApiError` mapping behaves consistently across services.

- **Correlation & logging**
  - [ ] Propagate and log `X-Correlation-Id` from frontend for all `/api/admin/*` requests.
  - [ ] Ensure structured logs capture service, endpoint, correlation id, user id, and role.

- **Testing**
  - [ ] Add unit tests for each controller/handler:
    - Happy paths, filter combinations, unauthorized and forbidden scenarios.
  - [ ] Add integration tests verifying that:
    - `/api/admin/*` endpoints respect role restrictions.
    - Data returned matches the shapes expected by `smartfund-frontend`.

---

### 6. AI Intelligence (Sentiment) for Admin

- **Gateway routing**
  - [x] Add YARP route `sentiment-v1-route`: match `/api/sentiment/v1/{**catch-all}`, cluster `sentiment-cluster`.
  - [x] Path transform: request to gateway `/api/sentiment/v1/sentiment/...` forwarded to service as `/api/v1/sentiment/...`.
  - [x] Apply `AuthorizationPolicy: RequireAuthenticated` on the route (JWT validated at gateway).
  - [x] Configure `sentiment-cluster` in `appsettings.json`, `appsettings.Development.json` (localhost:8000), and `appsettings.Production.json` (sentiment-service:8000).

- **SentimentAnalysisService (Python)**
  - [x] JWT bearer dependency: decode claims (no signature re-check; gateway validates). Extract `sub` and `roles` for `UserContext`.
  - [x] Require finance-admin roles (`FinanceSpecialist`, `Backoffice`, `Admin`) on: analyze-text, batch, ticker sentiment, history, and jobs endpoints via `require_finance_admin` in `app/core/security.py`.
  - [x] Health and root sentiment health remain unauthenticated for probes if needed.

- **Admin frontend**
  - [x] Dashboard: `MarketSentimentPulse` with configurable tickers (e.g. AAPL).
  - [x] Funds page: when a fund is selected, show `MarketSentimentPulse` for that fund (ticker = `fundId`) alongside the RAG panel.
  - [x] Flows page: show `MarketSentimentPulse` in sidebar; ticker = selected `fundId` or default AAPL.
  - Frontend calls `/api/sentiment/v1/sentiment/ticker/{ticker}` and history via existing `smartfund-frontend` API client and React Query hooks.

- **Optional follow-ups**
  - [x] Use `FinanceAdminOnly` on the sentiment route at gateway for parity with other admin APIs.
  - [x] Add RabbitMQ event publishing for sentiment shift alerts and wire NotificationService/ComplianceService consumers (ComplianceService consumes and logs; NotificationService contract documented for future implementation).
  - [x] Add sentiment context to risk/compliance breach detail (e.g. ticker sentiment for breached fund).

