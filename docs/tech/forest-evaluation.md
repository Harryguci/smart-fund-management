# Forest Feature — Use-Case Evaluation Report

**Branch:** `forest`  
**Evaluation Date:** 2026-04-20  
**Evaluator:** Claude Sonnet 4.6  
**Reference Spec:** [`docs/tech/forest.md`](forest.md)

---

## Executive Summary

The Forest feature introduces a **PriceForecastingService** (FastAPI/Python) paired with a fully wired **ForestDashboard** frontend. All five use-cases defined in the spec have corresponding API endpoints, Pydantic schemas, and UI components. However, all five backend endpoints currently return **hardcoded mock data** with `# TODO` markers in place of real ML inference. The service architecture is production-grade; the business logic is not yet implemented.

| UC | Title | Architecture | Business Logic | Frontend |
|---|---|:---:|:---:|:---:|
| UC1 | Asset Price Forecasting | ✅ | ❌ (mock) | ✅ |
| UC2 | Fair Value Valuation | ✅ | ❌ (mock) | ✅ |
| UC3 | Sentiment-Adjusted Price Impact | ⚠️ | ❌ (not wired) | ⚠️ |
| UC4 | AI Trade Recommendations | ✅ | ❌ (hardcoded) | ✅ |
| UC5 | Portfolio Stress Testing | ✅ | ❌ (mock) | ✅ |

---

## Detailed Use-Case Evaluation

---

### UC1 — Asset Price Forecasting

**Requirement:** Accept a ticker, run ML on historical price + volume time-series, return a line chart with actual prices vs a confidence-interval forecast cloud for 1 week / 1 month.

#### What is implemented

| Component | File | Status |
|---|---|---|
| API endpoint `POST /forecast/price` | `PriceForecastingService/app/api/v1/endpoints/forecast.py` | ✅ |
| Pydantic schema with confidence bounds | `app/schemas/forecast.py` | ✅ |
| `EnsembleForecaster` (LSTM + Transformer + vLLM + Prophet) | `app/ml/ensemble_forecaster.py` | ✅ (design) |
| LSTM & vLLM model stubs | `app/ml/price_lstm.py`, `app/ml/vllm_forecaster.py` | ✅ (stubs) |
| Frontend forecast chart with horizon selector | `features/ai-intelligence/components/price-forecast-chart.tsx` | ✅ |
| React Query hook with 10-min refresh | `features/ai-intelligence/queries/use-price-forecast.ts` | ✅ |

#### Gaps

- **Critical:** `forecast.py` builds its own hard-coded response (`current_price = 150.00`, linear trend) instead of calling `EnsembleForecaster`. The ML pipeline is designed but never instantiated in the request path.
- `GET /forecast/price/{symbol}/history` always returns an empty list — no persistence layer for forecast records.
- The forecast horizon dropdown in the frontend sends the `horizon` param, but the backend schema uses `horizon_days`. Field name mismatch will silently use the default (30 days) for all requests.

---

### UC2 — Automated Fair Value Valuation

**Requirement:** AI activates Financial RAG to read PDF financial reports, extracts fundamentals, runs DCF / P/E / P/B models, then emits a Target Price and Undervalued/Overvalued rating vs. the Redis live price.

#### What is implemented

| Component | File | Status |
|---|---|---|
| API endpoint `POST /valuation/fair-value` | `app/api/v1/endpoints/valuation.py` | ✅ |
| DCF + P/E + P/B response fields | `app/schemas/forecast.py:FairValueResponse` | ✅ |
| Rating logic (>15% upside = Undervalued) | `valuation.py:44-52` | ✅ (but on mock prices) |
| `RAGClient` integration client | `app/integrations/rag_client.py` | ✅ |
| Frontend `FairValueAnalysis` + `CompactFairValue` | `features/ai-intelligence/components/fair-value-analysis.tsx` | ✅ |

#### Gaps

- **Critical:** `RAGClient` is a fully built, production-ready HTTP client for `FinancialRAGService`, but it is **never imported or called** in `valuation.py`. The endpoint returns `dcf_value = 165.00` unconditionally.
- `FinancialRAGService` itself is still in `📋 Planned` state (per `index.md`). The valuation feature has a hard dependency on a service that does not exist yet.
- No real-time Redis price lookup. The spec requires comparing target price against the live market price from Redis; the current response hardcodes `current_price = 150.00`.

---

### UC3 — Sentiment-Adjusted Price Impact

**Requirement:** Continuously ingest financial news through SentimentAnalysisService, score sentiment, and when extreme negative events are detected (e.g., CEO arrest), immediately recalculate and push a downside price scenario alert.

#### What is implemented

| Component | File | Status |
|---|---|---|
| `SentimentClient` HTTP client | `app/integrations/sentiment_client.py` | ✅ |
| `get_ticker_sentiment()`, `get_sentiment_history()`, `get_top_movers()`, `analyze_text()` | `sentiment_client.py:26-134` | ✅ |
| `EnsembleForecaster.forecast()` accepts `sentiment_data` parameter | `app/ml/ensemble_forecaster.py:103` | ✅ |

#### Gaps

- **Critical — No dedicated UC3 endpoint.** The spec describes UC3 as a reactive adjustment layer; there is no `/sentiment-impact` or alert endpoint in the router.
- `SentimentClient` is never called from `forecast.py` or `recommendations.py`. Sentiment data never flows into any active request.
- **No real-time alert/push mechanism.** The spec explicitly calls for pushing notifications when a black-swan event is detected. There is no Celery task, WebSocket push, or notification trigger in the service.
- SentimentAnalysisService's `get_top_movers()` endpoint is used to detect significant shifts, but no polling loop monitors this.

---

### UC4 — AI Trade Recommendations (BUY / SELL / HOLD)

**Requirement:** Synthesize UC1 (forecast) + UC2 (fair value) + UC3 (sentiment) into a single action label with confidence score, and push an alert to the Fund Manager when price targets or stop-loss levels are approached.

#### What is implemented

| Component | File | Status |
|---|---|---|
| API endpoint `GET /recommendations/{symbol}` | `app/api/v1/endpoints/recommendations.py` | ✅ |
| `POST /recommendations/portfolio` for batch | `recommendations.py:67` | ✅ |
| `RecommendationResponse` with `action`, `confidence`, `target_price`, `stop_loss_price`, `reasoning` | `app/schemas/forecast.py` | ✅ |
| Frontend `RecommendationsPanel` | `features/ai-intelligence/components/recommendations-panel.tsx` | ✅ |

#### Gaps

- **Critical — Logic is symbol-name hardcoded, not synthesized.** The recommendation is determined by a static allowlist (`if symbol.upper() in ["AAPL", "MSFT", "GOOGL"]: action = "BUY"`). It does not read UC1 forecast data, UC2 valuation, or UC3 sentiment.
- No integration with `NotificationService`. The spec requires automatic alerts to the Fund Manager; there is no call to the existing `NotificationService` microservice.
- `BatchRecommendations` component in the dashboard renders with `data={[]}` — the batch query is never populated.

---

### UC5 — Portfolio Stress Testing

**Requirement:** Simulate scenarios (e.g., top-5 holdings drop 10%) and calculate the resulting NAV impact so analysts can rebalance proactively.

#### What is implemented

| Component | File | Status |
|---|---|---|
| API endpoint `POST /stress-test/portfolio` | `app/api/v1/endpoints/stress_test.py` | ✅ |
| 4 named scenarios (`market_crash`, `sector_downturn`, `inflation`, `interest_rate_shock`) | `stress_test.py:86-113` | ✅ |
| `GET /stress-test/scenarios` catalog | `stress_test.py:86` | ✅ |
| `POST /stress-test/custom-scenario` | `stress_test.py:117` | ✅ (stub) |
| `StressTestResponse` with `var_95`, `worst_case`, `best_case` | `app/schemas/forecast.py` | ✅ |
| Frontend `StressTestVisualization` + `CompactStressTest` | `features/ai-intelligence/components/stress-test-visualization.tsx` | ✅ |

#### Gaps

- **Critical — All scenario impacts are hardcoded constants.** `market_crash` always returns `-25.5%`, regardless of the portfolio submitted. The request body's `portfolio` dict is never read.
- No connection to the fund's actual NAV. The spec's core value ("if 5 holdings drop 10%, what does the fund NAV become?") requires reading holdings from `FundBalanceService` — this integration is absent.
- The frontend sends a `StressTestRequest` with `portfolioHoldings` (camelCase, typed array), but the backend schema defines `portfolio: dict` (flat symbol-weight map). The contract is mismatched.

---

## Infrastructure & Architecture Quality

These aspects are well-executed and production-ready:

| Item | Assessment |
|---|---|
| `PriceForecastingService` directory structure (FastAPI, Dockerfile, `docker-compose.yml`, `pyproject.toml`) | ✅ Clean, consistent with other AI services |
| Multi-tenancy `tenant_id` query param on all endpoints | ✅ Forward-compatible |
| `EnsembleForecaster` adaptive weight decay and RSI/MACD helpers | ✅ Solid ML design |
| `SentimentClient` + `RAGClient` with graceful fallback on HTTP errors | ✅ Resilient integration layer |
| React Query hooks with correct `staleTime` / `refetchInterval` per data freshness | ✅ |
| `ForestDashboard` 4-tab layout (Forecast / Fair Value / Recommendations / Stress Test) | ✅ Covers all UCs |

---

## Prioritized Gap List

| Priority | Gap | Affects |
|---|---|---|
| P0 | Wire `EnsembleForecaster` into `forecast.py` — replace mock with real inference | UC1 |
| P0 | Wire `SentimentClient` into `forecast.py` before ensemble call | UC1, UC3 |
| P0 | Wire `RAGClient` into `valuation.py` for fundamental extraction | UC2 |
| P0 | Replace ticker-allowlist logic in `recommendations.py` with actual UC1+UC2+UC3 synthesis | UC4 |
| P0 | Fix `StressTestRequest` schema — replace `portfolio: dict` with `holdings: list[PortfolioHolding]`; implement actual weighted impact math | UC5 |
| P1 | Fix `horizon` vs `horizon_days` field name mismatch between frontend and backend | UC1 |
| P1 | Fix `StressTestRequest` contract mismatch — frontend sends camelCase list, backend expects flat dict | UC5 |
| P1 | Add Celery task polling `SentimentClient.get_top_movers()` with threshold trigger | UC3 |
| P1 | Integrate `NotificationService` in recommendations when target/stop-loss is breached | UC4 |
| P2 | Implement `FinancialRAGService` (currently Planned) — UC2 cannot function without it | UC2 |
| P2 | Persist forecast records to DB so `/history` endpoints return real data | UC1, UC2, UC4 |
| P2 | Connect NAV calculation to `FundBalanceService` for real stress test output | UC5 |

---

## Conclusion

The Forest feature establishes a **complete, well-structured skeleton** for all five required use-cases. The service contracts, schemas, integration clients, ML architecture, and frontend are all coherent and aligned with the spec. The critical missing piece is uniform: **none of the five backend endpoints execute real logic**. Completing this feature requires replacing the five `TODO` stubs with the integration code the surrounding infrastructure already provides — the plumbing exists, the water just isn't flowing yet.

Estimated completion effort (backend only, excluding FinancialRAGService): **2–3 sprints** (P0 items).
