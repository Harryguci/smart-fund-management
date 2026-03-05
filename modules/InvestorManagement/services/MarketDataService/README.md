# Market Data Service

## Overview
`MarketDataService` ingests near real-time stock quotes from a third-party REST provider (polling) and distributes normalized data across SmartFund via:

- **Redis**: latest quote per symbol
- **PostgreSQL**: append-only quote history (time-series)
- **RabbitMQ**: `SFMS.MarketData` topic events (`market.quote.updated.*`, `market.alert.triggered.*`)
- **REST API** (via YARP): latest quotes, batch quotes, and history endpoints for admin UI + internal services

## Tech stack
- ASP.NET Core Minimal API (.NET 10)
- Dapper + Npgsql (PostgreSQL)
- StackExchange.Redis (Redis cache)
- RabbitMQ.Client (event publishing)
- JWT Bearer auth (validated against IdentityService)

## API (service-local)
All endpoints are under `/api/v1` (the gateway exposes them as `/api/market-data/v1/*`).

- `GET /api/v1/quotes/{symbol}`
- `GET /api/v1/quotes?symbols=AAPL,MSFT`
- `GET /api/v1/history/{symbol}?from=&to=&limit=`
- `GET /api/v1/symbols` (active symbols)
- `POST /api/v1/symbols` (add/update symbol polling tier)
- `DELETE /api/v1/symbols/{symbol}`

## Event bus
- Exchange: `SFMS.MarketData` (topic)
- Routing keys:
  - `market.quote.updated.{symbol}`
  - `market.alert.triggered.{ruleId}` (planned)

## Local development
1. Start infra (Postgres/Redis/RabbitMQ) via `modules/InvestorManagement/docker-compose.yml`.
2. Run the service:
   - `dotnet run --project modules/InvestorManagement/services/MarketDataService/src/MarketDataService.Api`

## Notes
Contract details live in `docs/MARKET_DATA_INTEGRATION_CONTRACTS.md`.

