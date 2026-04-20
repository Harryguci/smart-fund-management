# Implementation Plan - UC2, UC4, and UC5 Realization

This plan outlines the steps to move the **PriceForecastingService** from mock logic to real business logic for Use Cases 2, 4, and 5, while resolving major schema contract mismatches with the frontend.

## User Review Required

> [!IMPORTANT]
> **Schema Contract Alignment**: The current backend schemas for Valuation, Recommendations, and Stress Testing are significantly misaligned with the frontend TypeScript definitions (`price-forecasting.ts`). This plan prioritizes aligning the backend to the frontend's expectations to ensure the dashboard functions correctly.

> [!WARNING]
> **GPU Requirements**: Running real ML inference for multiple symbols simultaneously (Portfolio Recommendations) may require significant VRAM if multiple models are loaded.

## Proposed Changes

### 1. Schema & Contract Alignment
**File:** `modules/AIIntelligence/services/PriceForecastingService/app/schemas/forecast.py`

- [MODIFY] Update `FairValueRequest`/`Response` to match frontend (camelCase, recommendation field).
- [MODIFY] Update `RecommendationResponse` to match frontend (riskFactors, timeHorizon).
- [MODIFY] Refactor `StressTestRequest` to accept `portfolioHoldings` (array) and `scenarios` (array) instead of simple dict/string.
- [MODIFY] Implement `Config` with `populate_by_name = True` and an alias generator to handle the camelCase (frontend) vs snake_case (backend) discrepancy.

---

### 2. UC2: Fair Value Valuation
**Service:** `ValuationService` (New)
**Repository:** `ValuationRepository` (New)

- [NEW] `modules/AIIntelligence/services/PriceForecastingService/app/db/repositories/valuation_repository.py`: Handles persistence of fair value analyses.
- [NEW] `modules/AIIntelligence/services/PriceForecastingService/app/services/valuation_service.py`: 
    - Fetches current price via `MarketDataClient`.
    - Fetches fundamental metrics (Revenue Growth, EPS, Beta) via `RAGClient`.
    - Implements DCF (Discounted Cash Flow) and Relative Valuation (P/E, P/B) models.
    - Aggregates results into a final intrinsic value.
- [MODIFY] `modules/AIIntelligence/services/PriceForecastingService/app/api/v1/endpoints/valuation.py`: Wire to `ValuationService`.

---

### 3. UC4: AI Trade Recommendations
**Service:** `RecommendationService` (New)
**Repository:** `RecommendationRepository` (New)

- [NEW] `modules/AIIntelligence/services/PriceForecastingService/app/db/repositories/recommendation_repository.py`: Handles persistence of generated recommendations.
- [NEW] `modules/AIIntelligence/services/PriceForecastingService/app/services/recommendation_service.py`:
    - Orchestrates `ForecastService` (UC1), `ValuationService` (UC2), and `SentimentClient` (UC3).
    - **Logic**: 
        - Upside > 15% AND Forecast Trend > 0 AND Sentiment Bullish => **STRONG BUY**.
        - Disagreement between signals => **HOLD**.
    - Generates structured reasoning and risk factors.
- [MODIFY] `modules/AIIntelligence/services/PriceForecastingService/app/api/v1/endpoints/recommendations.py`: Replace allowlist logic with real service calls.

---

### 4. UC5: Portfolio Stress Testing
**Service:** `StressTestService` (New)

- [NEW] `modules/AIIntelligence/services/PriceForecastingService/app/services/stress_test_service.py`:
    - Iterates through `portfolioHoldings`.
    - Fetches beta for each symbol via `MarketDataClient`.
    - Calculates impact: `HoldingValue * MarketShock * Beta`.
    - Aggregates scenarios for multi-scenario reporting.
- [MODIFY] `modules/AIIntelligence/services/PriceForecastingService/app/api/v1/endpoints/stress_test.py`: Wire to `StressTestService`.

---

### 5. UC3: Advanced Sentiment Alerts (P1)
**Infra:** Celery + Redis

- [MODIFY] `modules/AIIntelligence/services/PriceForecastingService/app/core/celery_app.py`: Configure Celery worker.
- [NEW] `modules/AIIntelligence/services/PriceForecastingService/app/tasks/sentiment_tasks.py`: Background task to periodically check top portfolio symbols and trigger alerts.

## Open Questions

1. **Valuation Defaults**: Since `RAGClient` might fail to find specific metrics like "Terminal Growth Rate", what are the acceptable financial defaults for the fund? (Proposed: 2% terminal growth, 10% discount rate).
2. **Stress Test Beta**: Should we calculate Beta dynamically from historical data or rely on `RAGClient` extracting it from reports? (Proposed: MarketDataClient calculation for accuracy).

## Verification Plan

### Automated Tests
- `pytest tests/test_valuation_logic.py`: Verify DCF math.
- `pytest tests/test_recommendation_matrix.py`: Verify BUY/SELL logic with various input combinations.
- `test_contract_compliance.py`: Specifically verify that API responses match the `price-forecasting.ts` TypeScript interfaces.

### Manual Verification
1. Call `POST /valuation/fair-value` and verify it uses data from the PDF via `RAGClient`.
2. Call `POST /stress-test/portfolio` with a list of holdings and verify weighted impact calculations.
3. Verify Forest Dashboard displays real data instead of mock indicators.
