# Market data testing + observability checklist

## Unit tests
- `MarketDataService.Tests` (xUnit) covers:
  - `MockQuoteProvider` basic output sanity
  - `RestJsonQuoteProvider` JSON array parsing

Run:

```bash
dotnet test modules/InvestorManagement/services/MarketDataService/tests/MarketDataService.Tests/MarketDataService.Tests.csproj -c Release
```

## Service diagnostics
`MarketDataService` exposes a lightweight stats endpoint (JWT required):

- `GET /api/v1/stats` (via gateway: `GET /api/market-data/v1/stats`)
  - last poll timestamps
  - last symbols/quotes counts
  - last error (if any)

## Load test (k6)
Script:
- `tools/load-tests/market-data-quotes.k6.js`

Example run:

```bash
k6 run tools/load-tests/market-data-quotes.k6.js ^
  -e BASE_URL=http://localhost:5050 ^
  -e SYMBOLS=AAPL,MSFT,TSLA ^
  -e TOKEN=<jwt>
```

## Metrics to watch (recommended)
- Provider latency and error rates (HTTP 429/5xx)\n- Quote lag: `now - tsUtc`\n- Quote throughput: quotes/sec ingested\n- Alert trigger rate + cooldown effectiveness\n- Redis availability/latency\n- Postgres insert latency and table growth

