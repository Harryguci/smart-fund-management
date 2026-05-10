# SFMS Required Reports – Data Readiness Assessment

**Date:** 2026-05-10  
**Source:** `docs/business/required_reports.md`  
**Scope:** Evaluate which of the ~17 report templates have ready data in the current codebase and which require further development.

---

## 1. NAV Calculation & Fund Accounting Templates

### 1.1 Net Asset Value (NAV) Report

| Criterion      | Status       |
| -------------- | ------------ |
| Data available | ✅ **READY** |
| Backend API    | ✅ **READY** |
| Frontend       | ✅ **READY** |

**Evidence:**

- `accounting.NavCalculations` table stores `TotalAssets`, `TotalLiabilities`, `OutstandingShares`, `NavPerShare` per calculation date.
- `NavCalculatorService.CalculateNavAsync()` pulls Holdings (cash + mark-to-market securities via `IMarketPriceProvider`) and Liabilities, computes NAV per share, and persists to both `accounting.NavCalculations` and `fund_balance.nav_calculation_runs`.
- `FundBalanceService` exposes `GET /api/admin/funds/{fundId}/nav/history` and `POST /api/admin/funds/{fundId}/nav/trigger`.
- Frontend admin page exists at `/admin/accounting/nav`.

**Export endpoints built:** `GET /api/admin/funds/{fundId}/nav/export?format=pdf|xlsx|csv&fromDate=&toDate=` via `FundBalanceService` (`NavExportEndpoints.cs`). Renderers: `NavExportPdfRenderer.cs`, `NavExportExcelRenderer.cs`, `NavExportCsvRenderer.cs`. Frontend export buttons (PDF/Excel/CSV) active on `/admin/accounting/nav`.

**Gap:** None. This is the most mature report. Export infrastructure complete.

---

### 1.2 Fund Financial Statements (Balance Sheet, Income Statement, Cash Flow)

| Criterion      | Status         |
| -------------- | -------------- |
| Data available | ⚠️ **PARTIAL** |

**What exists:**

- **Balance Sheet** – Assets side: `accounting.Holdings` (cash + securities marked to market). Liabilities side: `accounting.Liabilities` (accrued fees, payables by type and status). NAV = equity proxy.
- **Income Statement** – No dedicated revenue/expense journal. Market price changes in `MarketPrices` can proxy unrealized gains/losses. `CostBasis` on Holdings enables realized P&L on disposition – but there is no structured **General Ledger** with accounts for dividend income, interest income, management fees, custodian fees, trading commissions, or tax provisions.
- **Cash Flow Statement** – `FundBalanceService` has `GET /api/admin/funds/{fundId}/flow-analytics`. Certificate subscription/redemption flows are tracked in the fund_balance schema. However, operating/investing/financing classification is absent.

**What is missing:**

1. A **General Ledger / Journal Entry** table with accounts (Chart of Accounts), debit/credit amounts, and posting dates.
2. Fee accrual automation (management fee, custodian fee) tied to AUM or NAV.
3. Income recognition entries for dividends and bond coupons.
4. Cash flow classification logic (operating vs. investing vs. financing).

**Effort:** Medium-Large. Requires accounting domain modeling (CoA, double-entry journals).

---

### 1.3 Distribution Agent Commission Report

| Criterion      | Status           |
| -------------- | ---------------- |
| Data available | ❌ **NOT READY** |

**What is missing:**

- No `DistributionAgent` entity or table.
- No commission rate configuration per agent/class.
- No link between agents and certificate subscriptions.
- No commission calculation or accrual logic.

**Effort:** Medium. New entities + calculation service.

---

## 2. Portfolio & Investment Operations Templates

### 2.1 Fund Investment Performance & Portfolio Report

| Criterion      | Status                       |
| -------------- | ---------------------------- |
| Data available | ✅ **READY** (substantially) |
| Backend API    | ✅ **READY**                 |
| Frontend       | ✅ **READY**                 |

**Evidence:**

- `TradingService` provides: portfolios, positions (with quantity), orders (full lifecycle: draft→submitted→approved→executed), executions (price, quantity), allocation plans/targets, and allocation analyses that compare actual vs. target weights.
- `GET /api/admin/trading/portfolios/{id}/valuation/preview` computes real-time portfolio value using live market quotes.
- `FundBalanceService` provides `GET /api/admin/funds/summary` with AUM and NAV.
- `accounting.Holdings` provides cost basis for performance (CostBasis vs. mark-to-market via `MarketPrices` or MarketDataService quotes).
- Frontend: `/admin/funds/portfolio`.

**Export endpoints built:** `GET /api/admin/trading/portfolios/{portfolioId}/report/export?format=pdf|xlsx|csv` via `TradingService` (`PortfolioReportEndpoints.cs`). Renderers: `PortfolioReportPdfRenderer.cs` (KPI cards + holdings table), `PortfolioReportExcelRenderer.cs` (Summary + Holdings sheets), `PortfolioReportCsvRenderer.cs`. Frontend export buttons (PDF/Excel/CSV) active on `/admin/funds/portfolio`.

**Minor gap:** No formal **benchmark comparison** (e.g., VN-Index, custom benchmark). Allocation analyses exist but are plan-vs-actual, not vs. market index.

**Effort:** Small – add benchmark index data feed and comparison logic.

---

## 3. Compliance, Risk & Regulatory Templates

### 3.1 Financial Safety Ratio Report

| Criterion      | Status         |
| -------------- | -------------- |
| Data available | ⚠️ **PARTIAL** |

**What exists:**

- `ComplianceService`: `GET /api/admin/compliance/breaches` with filters by status, severity, fund, rule code.
- `TradingService`: Allocation plans define target percentages per asset class/sector; allocation analyses detect drift.

**What is missing:**

- No **safety ratio rules engine** tied to fund charter limits (e.g., max % in single stock, max % in illiquid assets, leverage limits).
- No **continuous monitoring** that automatically flags breaches when positions change.
- No specific safety ratio calculation formulas (e.g., concentration ratio, liquidity coverage ratio).

**Effort:** Medium. Define rule schemas, build monitoring worker that evaluates holdings against rules.

---

### 3.2 Anti-Money Laundering (AML) Report

| Criterion      | Status         |
| -------------- | -------------- |
| Data available | ⚠️ **PARTIAL** |

**What exists:**

- `ComplianceService` has AML/PEP screening infrastructure (database `sfms_compliance`, dedicated service).
- `GET /api/admin/compliance/breaches` with severity/status classification.
- Audit logs via `AuditService` (`sfms_audit`) provide traceability.

**What is missing:**

- No **structured AML report template** (suspicious transaction report format).
- No **transaction monitoring rules** (large cash, structuring, high-risk jurisdictions).
- No integration with external sanctions/PEP lists (mentioned as planned but implementation unclear).

**Effort:** Medium. Report template + transaction monitoring rules + watchlist integration.

---

### 3.3 Key Risk Indicators (KRIs) & Operational Error Report

| Criterion      | Status         |
| -------------- | -------------- |
| Data available | ⚠️ **PARTIAL** |

**What exists:**

- `AuditService` logs entity changes across all services.
- `ComplianceService` breaches provide a form of risk event tracking.

**What is missing:**

- No **KRI definitions** (e.g., trade error rate, settlement fail rate, NAV calculation error rate, system downtime).
- No **operational error categorization** taxonomy.
- No statistical aggregation over time periods.

**Effort:** Medium. Define KRI catalog, build aggregation queries over audit logs.

---

### 3.4 Staff Personal Transaction Report

| Criterion      | Status           |
| -------------- | ---------------- |
| Data available | ❌ **NOT READY** |

**What is missing:**

- No staff personal trading account registry.
- No linkage between Identity users (staff) and trading accounts.
- No mechanism to flag staff trades against fund trades for front-running detection.
- No personal trade pre-clearance workflow.

**Effort:** Large. New entities, workflow, and surveillance logic.

---

### 3.5 State Securities Commission (UBCKNN) Reports

| Criterion      | Status           |
| -------------- | ---------------- |
| Data available | ❌ **NOT READY** |

**What is missing:**

- No UBCKNN-specific report templates.
- No mapping of internal data to UBCKNN filing formats.
- Regulatory report generation pipeline absent.

**Effort:** Large. Requires domain knowledge of UBCKNN requirements, templates, and filing procedures.

---

## 4. Investor Management Templates

### 4.1 Investor Balance & Transaction Statement

| Criterion      | Status       |
| -------------- | ------------ |
| Data available | ✅ **READY** |
| Backend API    | ✅ **READY** |

**Evidence:**

- `FundBalanceService` provides comprehensive certificate management:
  - `GET /api/admin/funds/certificates/positions` – investor-level certificate balances
  - `GET /api/admin/funds/certificates/movements` – full transaction history (subscriptions, redemptions, transfers)
  - `GET /api/admin/funds/certificates/requests` – pending/completed subscription & redemption orders
  - `GET /api/admin/funds/certificates/cap-table` – aggregated cap table per fund
  - `GET /api/admin/funds/certificates/ledger-reconciliation` – reconciliation view
- Certificate requests support full lifecycle: create → approve → reject → execute.
- Certificate transfers support: create → submit → approve → reject → settle → cancel.
- `TradingService` provides certificate types and balances per portfolio.

**Export endpoint built:** `GET /api/investor/statement/export?format=pdf` via `FundBalanceService` (`InvestorStatementEndpoints.cs`). Renderer: `InvestorStatementPdfRenderer.cs` (positions table + transaction history). Export API client function added to `src/lib/api/admin/funds.ts` (`exportInvestorStatement()`).

**Gap:** None significant. Export infrastructure complete. Frontend export button integration on investor dashboard pending.

**Effort:** Small – frontend button wiring.

---

## 5. AI Intelligence & Predictive Templates

### 5.1 Liquidity & Cash Flow Forecast Report

| Criterion      | Status         |
| -------------- | -------------- |
| Data available | ⚠️ **PARTIAL** |

**What exists:**

- `FundBalanceService`: `GET /api/admin/funds/{fundId}/flow-analytics` provides historical subscription/redemption trends.
- `PredictiveAnalyticsService` (Python) generates analysis reports with AI forecasts.
- `PriceForecastingService` (Python) provides ML-based price predictions.
- Historical certificate request data is available for training forecast models.

**What is missing:**

- No **liquidity forecast model** that predicts net cash flows (subscriptions minus redemptions) over future periods.
- No integration between forecast output and actionable alerts.
- No **cash buffer recommendation** logic (minimum liquidity threshold).

**Effort:** Medium. Build forecast model on historical flow data, integrate with notification service.

---

### 5.2 Portfolio Stress Testing & Trade Recommendation Report

| Criterion      | Status         |
| -------------- | -------------- |
| Data available | ⚠️ **PARTIAL** |

**What exists:**

- **AI Module sub-services:**
  - `SentimentAnalysisService` – NLP sentiment from news (produces `SentimentShiftDetected` events consumed by ComplianceService)
  - `PriceForecastingService` – ML price predictions
  - `PredictiveAnalyticsService` – generates per-symbol analysis reports with technical indicators, news sentiment, AI forecasts, and **Buy/Sell/Hold signals**; exports to DOCX
  - `FinancialRAGService` – RAG-based intelligence for contextual analysis
- Frontend: `/admin/ai-reports` page with per-symbol report listing, regeneration, DOCX download.
- `AIAnalysisReport` React component rendered on `/admin/market/[symbol]`.

**What is missing:**

- No **portfolio-level stress testing** – current analysis is per-symbol, not aggregated across the portfolio under correlated shock scenarios (e.g., interest rate shock, FX shock, market crash).
- No **trade recommendation aggregation** (combining per-symbol signals into portfolio rebalancing suggestions).
- No **scenario simulation engine** (Monte Carlo, historical VaR, etc.).

**Effort:** Medium-Large. Build portfolio aggregation layer over per-symbol AI outputs; add stress scenario engine.

---

## Summary Matrix

| #   | Report Template                          | Data | API | Frontend | Overall       |
| --- | ---------------------------------------- | ---- | --- | -------- | ------------- |
| 1.1 | NAV Report                               | ✅   | ✅  | ✅       | **READY**     |
| 1.2 | Financial Statements (BS/IS/CF)          | ⚠️   | ⚠️  | ❌       | **PARTIAL**   |
| 1.3 | Distribution Agent Commission            | ❌   | ❌  | ❌       | **NOT READY** |
| 2.1 | Performance & Portfolio Report           | ✅   | ✅  | ✅       | **READY**     |
| 3.1 | Financial Safety Ratio                   | ⚠️   | ⚠️  | ❌       | **PARTIAL**   |
| 3.2 | AML Report                               | ⚠️   | ⚠️  | ❌       | **PARTIAL**   |
| 3.3 | KRIs & Operational Error                 | ⚠️   | ❌  | ❌       | **PARTIAL**   |
| 3.4 | Staff Personal Transaction               | ❌   | ❌  | ❌       | **NOT READY** |
| 3.5 | UBCKNN Reports                           | ❌   | ❌  | ❌       | **NOT READY** |
| 4.1 | Investor Balance & Transaction Statement | ✅   | ✅  | ✅       | **READY**     |
| 5.1 | Liquidity & Cash Flow Forecast           | ⚠️   | ⚠️  | ❌       | **PARTIAL**   |
| 5.2 | Stress Testing & Trade Recommendation    | ⚠️   | ⚠️  | ⚠️       | **PARTIAL**   |

**Count:** 3 READY · 7 PARTIAL · 3 NOT READY

---

## Next-Move Plan (Recommended Sequence)

### Phase 1 – Ship What's Ready (2-3 weeks)

1. **NAV Report** – Add PDF/Excel export + scheduled email distribution (data and API already complete).
2. **Performance & Portfolio Report** – Add benchmark comparison (VN-Index feed), formalize export template with ROI/PnL calculations.
3. **Investor Balance & Transaction Statement** – Build client-facing PDF template; integrate with existing certificate position/movement APIs.

### Phase 2 – Complete the Accounting Core (3-4 weeks)

4. **Fund Financial Statements** – Build General Ledger module:
   - Chart of Accounts
   - Journal Entry table
   - Automated fee accrual (management fee, custodian fee)
   - Income recognition for dividends/coupons
   - Cash flow classification
   - Generate Balance Sheet, Income Statement, Cash Flow Statement from GL

5. **Distribution Agent Commission** – Build:
   - DistributionAgent entity
   - Commission rate configuration
   - Commission calculation on settled subscriptions
   - Commission payable accrual in GL

### Phase 3 – Compliance & Risk Foundation (4-6 weeks)

6. **Financial Safety Ratio** – Build rules engine:
   - Define safety ratio rules (concentration, liquidity, leverage)
   - Real-time monitoring worker that checks holdings against limits
   - Breach alert generation
   - Dashboard view

7. **AML Report** – Complete AML module:
   - Transaction monitoring rules
   - Suspicious transaction report template
   - PEP/Sanctions list integration

8. **KRI & Operational Error Report** – Build:
   - KRI catalog definitions
   - Operational error event tracking
   - Periodic aggregation and statistical dashboard

### Phase 4 – Advanced & Regulatory (6-8 weeks)

9. **Liquidity & Cash Flow Forecast** – Build forecast model on historical flow data; integrate with notification service for alerts.

10. **Portfolio Stress Testing** – Build portfolio-level aggregation over AI per-symbol outputs; add Monte Carlo / historical scenario engine.

11. **Staff Personal Transaction Report** – Build staff trading registry, pre-clearance workflow, surveillance logic.

12. **UBCKNN Reports** – Research UBCKNN filing requirements; build standardized report templates and generation pipeline.

---

## Architectural Recommendation

All reports should follow a unified pattern:

1. **Data Layer** – Aggregated via repository/services from existing microservices (Accounting, Trading, Compliance, FundBalance, AI).
2. **Report Engine** – A dedicated **Report Generation Service** (new .NET minimal API or extend existing service) that:
   - Accepts report type + parameters
   - Pulls data from appropriate services
   - Renders to PDF/Word/Excel using a templating library (e.g., QuestPDF, ClosedXML)
   - Stores generated reports and provides download/history endpoints
3. **Frontend** – Admin report dashboard at `/admin/reports` with parameterized generation and download.
4. **Scheduling** – Hangfire or Quartz.NET for periodic auto-generation (daily NAV, monthly statements, weekly compliance).
