# Predictive Analytics Service – Architecture

**Status**: MVP  
**Service**: PredictiveAnalyticsService (Python FastAPI, port 8002)

---

## Purpose

Provide flows forecast and liquidity alerts for the finance admin console. The service consumes historical fund flows from FundBalanceService and returns a simple forecast (daily expected net flow with p10/p90) and optional liquidity alerts based on recent and projected outflows.

---

## API Endpoints

| Method | Path (at service) | Description |
|--------|-------------------|-------------|
| GET | `/api/v1/flows/forecast?fundId=&horizonDays=` | Time series of expected net flows (and p10/p90) for the next N days |
| GET | `/api/v1/flows/liquidity-alerts?fundId=` | Current liquidity-related alerts for the fund |

Gateway exposes these as `/api/analytics/v1/flows/forecast` and `/api/analytics/v1/flows/liquidity-alerts` with `FinanceAdminOnly` policy.

---

## Data Flow

1. Admin UI (flows page or dashboard) calls the gateway with a finance-admin JWT.
2. Gateway forwards to PredictiveAnalyticsService with path rewritten to `/api/v1/flows/...`.
3. PredictiveAnalyticsService forwards the same JWT to FundBalanceService `GET /api/admin/funds/flows?fromDate=&toDate=&fundId=` to fetch historical flows.
4. Service aggregates flows by day (subscription − redemption), computes mean daily net flow and standard deviation, and builds forecast points (one per day for `horizonDays`) with p10/p90.
5. Liquidity alerts: if recent 7-day mean net flow is below a threshold, or projected 7-day outflow exceeds a threshold, one or more alerts are returned.

---

## Configuration

- **FUND_BALANCE_SERVICE_URL**: Base URL of FundBalanceService (e.g. `http://host.docker.internal:44303` for local dev). If unset, forecast returns empty points and alerts return empty list.
- **PORT**: 8002 (default).

---

## Auth

Same pattern as SentimentAnalysisService: gateway validates JWT and applies `FinanceAdminOnly`. The Python service decodes claims (no signature verify) and enforces `require_finance_admin` (roles: FinanceSpecialist, Backoffice, Admin). The same Bearer token is forwarded when calling FundBalanceService so that the flows request is authorized.
