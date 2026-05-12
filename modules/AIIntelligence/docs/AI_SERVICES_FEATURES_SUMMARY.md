# AI Services Features Summary

**Scope**: PredictiveAnalyticsService and PriceForecastingService  
**Date**: 2026-05-12

## Executive View

The SmartFund AI layer is split into two distinct services:

- `PredictiveAnalyticsService` focuses on fund-level flows forecasting and liquidity risk alerts.
- `PriceForecastingService` focuses on symbol-level price prediction, fair value analysis, recommendations, stress testing, and backtesting.

The split is useful operationally:

- `PredictiveAnalyticsService` is finance-admin oriented and answers "what is the fund liquidity outlook?"
- `PriceForecastingService` is market-analysis oriented and answers "what should we expect for this symbol, and what should we do about it?"

## PredictiveAnalyticsService

### Core features

- Forecasts daily expected net fund flows for a requested horizon.
- Computes simple uncertainty bounds using historical flow dispersion.
- Returns liquidity alerts when recent outflows or projected outflows cross configured thresholds.
- Optionally enriches forecasts with an end-of-day market benchmark context.
- Publishes forecast-updated events to RabbitMQ.
- Runs scheduled forecast and analysis background tasks on startup.
- Exposes a health check that verifies database and Redis connectivity.

### Implemented API surface

- `GET /api/v1/flows/forecast`
- `GET /api/v1/flows/liquidity-alerts`

### Behavior notes

- Forecasting uses historical flows from `FundBalanceService`.
- The service aggregates flows by day, then uses the mean and standard deviation to derive the forecast band.
- If no flow history is available, it returns an empty or zero-valued forecast rather than failing the request.
- Liquidity alerts are rule-based rather than model-based.

### Key integrations

- `FundBalanceService` for historical flow data.
- `MarketDataService` for optional benchmark context.
- RabbitMQ for forecast events.
- Redis for runtime state and caching.

## PriceForecastingService

### Core features

- Generates symbol-level price forecasts.
- Supports an ensemble forecast path and a Prophet fallback path when history is limited.
- Optionally adds sentiment input to the forecast pipeline.
- Persists forecasts and forecast history to PostgreSQL.
- Provides a transformer-based forecast endpoint for the multi-modal path.
- Calculates fair value using DCF, P/E, and P/B methods.
- Converts valuation output into BUY / SELL / HOLD recommendations.
- Produces portfolio-level recommendations from multiple holdings.
- Runs portfolio stress tests across default, custom, and frontend-aligned scenarios.
- Supports backtesting, forecast evaluation, and adaptive ensemble weights.

### Implemented API surface

- `POST /api/v1/forecast/price`
- `POST /api/v1/forecast/transformer`
- `GET /api/v1/forecast/price/{symbol}/history`
- `GET /api/v1/forecast/price/{symbol}/latest`
- `POST /api/v1/valuation/fair-value`
- `POST /api/v1/valuation/fair-value/frontend`
- `GET /api/v1/valuation/fair-value/{symbol}`
- `GET /api/v1/valuation/fair-value/{symbol}/latest`
- `GET /api/v1/recommendations/{symbol}`
- `GET /api/v1/recommendations/{symbol}/frontend`
- `POST /api/v1/recommendations/portfolio`
- `POST /api/v1/recommendations/portfolio/frontend`
- `GET /api/v1/recommendations/{symbol}/history`
- `POST /api/v1/stress-test/portfolio`
- `POST /api/v1/stress-test/portfolio/frontend`
- `GET /api/v1/stress-test/scenarios`
- `POST /api/v1/stress-test/custom-scenario`
- `POST /api/v1/backtest/run`
- `POST /api/v1/backtest/evaluate`
- `GET /api/v1/backtest/weights`

### Forecast pipeline notes

- Pulls approximately one year of historical market data.
- Adds sentiment data when available.
- Uses the ensemble model when there is enough history.
- Falls back to Prophet when the history window is too short.
- Falls back again to a deterministic forecast if model execution fails.

### Valuation and recommendation notes

- Valuation combines DCF, P/E, and P/B analysis using current price plus fundamentals from the RAG service.
- Recommendations combine forecast trend, valuation signal, sentiment signal, and current price.
- Portfolio recommendations aggregate individual symbol recommendations into a portfolio view.

### Risk and validation notes

- Stress testing estimates portfolio impact under market and sector shocks.
- Backtesting measures forecast quality using MAE, RMSE, MAPE, directional accuracy, and Theil's U.
- Ensemble weights are exposed so model performance can be inspected.

### Key integrations

- `MarketDataService` for quotes and historical bars.
- `SentimentAnalysisService` for sentiment input.
- `FinancialRAGService` for fundamental metrics.
- PostgreSQL for forecast, valuation, recommendation, and model history.
- Redis and RabbitMQ for runtime and event-driven coordination.

## Current Implementation Observations

- `PredictiveAnalyticsService` is narrowly implemented around flows and liquidity. Older documentation language about broader price forecasting should be treated as descriptive, not the current public API.
- `PriceForecastingService` is the service that currently owns the broad symbol-level forecasting workflow.
- A few history/latest endpoints in the price service are present but still return placeholder or partial behavior for valuation and recommendation history.

## Practical Summary

If you need a short product summary:

- `PredictiveAnalyticsService` helps finance admins monitor fund liquidity risk with flow forecasts and alerts.
- `PriceForecastingService` helps analysts forecast symbol prices, estimate fair value, generate recommendations, and stress test portfolios.

