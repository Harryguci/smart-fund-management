# Market Data Integration Contracts (Real-time via REST polling)

This document defines **SmartFund internal contracts** for consuming a third-party stock market data provider via **REST polling**, then distributing normalized data to services/UI via **APIs, Redis cache, PostgreSQL history, and RabbitMQ events**.

## Scope

- **Input**: Third-party REST stock data (quotes and optional candles).
- **Outputs**:
  - **Internal API** (via YARP): latest quotes, batch quotes, history, alert rules/events, optional SSE stream.
  - **Redis**: latest quote per symbol.
  - **PostgreSQL**: append-only quote history (+ optional candle rollups).
  - **RabbitMQ**: quote update + alerts events.

## Provider (external) minimum expectations

SmartFund expects the provider can supply at least:

- **Batch quotes** (preferred): `GET /quotes?symbols=AAPL,MSFT,...`
  - If not available, SmartFund will poll per-symbol with concurrency controls.
- **Quote timestamps**: either a provider timestamp or a monotonic sequence; otherwise SmartFund uses ingest time as `provider_ts_utc=null`.

### Provider auth

Supported modes (configured in `MarketDataService` settings):

- **API key in header**: `X-API-Key: ...` or `Authorization: Bearer ...`
- **API key in query string** (last resort)

### Provider rate limit constraints (assumed)

Because provider details are not finalized, SmartFund enforces internal throttles:

- **Global request budget**: `MAX_REQUESTS_PER_MINUTE`
- **Burst control**: token bucket per host
- **Batching**: prefer batch quotes; split into chunks `MAX_SYMBOLS_PER_REQUEST`
- **Backoff** on 429/503 with jitter

## SmartFund freshness SLA (NAV-critical)

### Quote freshness policy

- **Fresh quote**: `now_utc - quote.ts_utc <= MAX_QUOTE_AGE_SECONDS`
- **Stale quote**: older than threshold
- Default: `MAX_QUOTE_AGE_SECONDS=10` during trading hours; configurable per environment.

### NAV handling when quotes are stale

`FundBalanceService` must choose one of these per request (configurable):

- **Fail-fast**: reject NAV calc with 503 + “market data stale”
- **Degrade**: use last-known price if not older than `MAX_QUOTE_DEGRADE_SECONDS` and flag result as degraded
- **Fallback**: use previous day close (only if explicitly allowed)

## Normalized data model (internal)

### Quote

```json
{
  "symbol": "AAPL",
  "currency": "USD",
  "lastPrice": 191.23,
  "bid": 191.20,
  "ask": 191.25,
  "volume": 123456,
  "tsUtc": "2026-03-05T12:34:56.789Z",
  "providerTsUtc": "2026-03-05T12:34:56.700Z",
  "provider": "providerName",
  "sequence": 987654321
}
```

Rules:
- `tsUtc` is the **market timestamp** (preferred) or provider timestamp; otherwise use ingest timestamp.
- `providerTsUtc` may be null.
- `sequence` may be null.

### Candle (optional)

```json
{
  "symbol": "AAPL",
  "interval": "1m",
  "bucketTsUtc": "2026-03-05T12:34:00Z",
  "open": 191.10,
  "high": 191.40,
  "low": 191.05,
  "close": 191.23,
  "volume": 12000
}
```

## Redis contract

### Keys

- `quote:{SYMBOL}` → JSON normalized `Quote`
  - Example: `quote:AAPL`

### TTL

- Default: **no TTL** (latest quote is overwritten); staleness is derived from `tsUtc`.
- Optional: set TTL to e.g. 1 hour to prevent infinite growth if keys churn.

## PostgreSQL contract

Database: `sfms_market_data` (schema: `market_data`)

### Tables (minimum)

- `market_symbols(symbol, is_active, polling_tier, created_at)`
- `market_quotes(symbol, ts_utc, last_price, bid, ask, volume, currency, provider, provider_ts_utc, sequence, ingested_at, ingest_id)`
- `market_alert_rules(...)`
- `market_alert_events(...)`

Retention:
- Raw ticks retention is environment-specific (e.g. 7–30 days) + rollups for longer-term charts.

## RabbitMQ contract

Exchange: `SFMS.MarketData` (**topic**)

### Event: `market.quote.updated`

- Routing key: `market.quote.updated.{symbol}` (e.g. `market.quote.updated.AAPL`)
- Payload: normalized `Quote` + `ingestedAt`

### Event: `market.quote.stale` (optional)

- Routing key: `market.quote.stale.{symbol}`
- Payload: `symbol`, `lastSeenTsUtc`, `ageSeconds`, `detectedAt`

### Event: `market.alert.triggered`

- Routing key: `market.alert.triggered.{ruleId}`
- Payload: `ruleId`, `symbol`, `condition`, `triggerPrice`, `triggeredAt`, `severity`

## Internal API contract (MarketDataService)

All endpoints are under the service prefix `/api/v1` and are exposed via gateway as `/api/market-data/v1/*`.

- `GET /api/v1/quotes/{symbol}`
- `GET /api/v1/quotes?symbols=AAPL,MSFT`
- `GET /api/v1/history/{symbol}?from=...&to=...&limit=...`
- `GET /api/v1/alerts/rules` / `POST /api/v1/alerts/rules`
- `GET /api/v1/alerts/events`
- Optional: `GET /api/v1/stream/quotes?symbols=...` (SSE)

Auth:
- Gateway enforces `FinanceAdminOnly` (recommended). Service still validates JWT like other Minimal API services.

