# Market Realtime Data and Personal Dashboard Evaluation & Plan

## Goal
Enhance two capabilities across backend and frontend:
- **Market realtime data** (true push-based updates with predictable latency)
- **Personal market dashboard** (per-user watchlist/layout/preferences with cross-device persistence)

## Current-State Evaluation

### What exists today
- Market quote ingestion exists in `MarketDataService` via polling worker, Redis cache, and RabbitMQ publication (`market.quote.updated.{symbol}`, `market.alert.triggered.{ruleId}`): [MarketDataPollingWorker.cs](../modules/InvestorManagement/services/MarketDataService/src/MarketDataService.Api/Workers/MarketDataPollingWorker.cs).
- Market APIs already support quotes/history/symbol management/overrides/alerts/EOD: [MarketDataEndpoints.cs](../modules/InvestorManagement/services/MarketDataService/src/MarketDataService.Api/MarketDataEndpoints.cs).
- Frontend market pages are implemented (investor stock board + admin market intelligence):
  - [dashboard/page.tsx](../smartfund-frontend/src/app/(protected)/dashboard/page.tsx)
  - [admin/market/page.tsx](../smartfund-frontend/src/app/(admin)/admin/market/page.tsx)
- Frontend data refresh is polling through React Query hooks (2s/5s/8s/15s intervals), not push streaming.
- User watchlist personalization exists only in browser local storage: [use-watchlist.ts](../smartfund-frontend/src/features/market-data/watchlist/use-watchlist.ts).

### Key gaps
- No WebSocket/SSE/SignalR channel from backend to browser for live quote delivery.
- Event bus quote updates are not bridged to a client-facing realtime stream.
- No server-side storage/API for personal dashboard configuration (widgets/layout/benchmarks/default symbols).
- Current gateway policy for market route is finance-admin scoped, which conflicts with investor-facing personalized market dashboard expansion: [appsettings.json](../modules/InvestorManagement/gateway/ApiGateway/appsettings.json).
- Some market UI modules remain static/mock (e.g., sector heatmap on admin market page), reducing perceived realtime quality.

## Target Architecture (MVP to Production)

```mermaid
flowchart LR
  marketProvider[MarketProvider] --> pollingWorker[MarketDataPollingWorker]
  pollingWorker --> redisCache[RedisQuoteCache]
  pollingWorker --> quoteTopic[RabbitMQQuoteTopic]
  quoteTopic --> streamBridge[RealtimeStreamBridge]
  streamBridge --> wsHub[WebSocketOrSSEHub]
  wsHub --> investorDashboard[InvestorDashboard]
  wsHub --> adminDashboard[AdminMarketDashboard]
  investorDashboard --> prefApi[DashboardPreferencesAPI]
  adminDashboard --> prefApi
  prefApi --> prefStore[(PreferencesDB)]
```

## Implementation Plan

### Phase 1: Backend foundation for personal dashboard
- Add a user preferences aggregate/table for market dashboard settings (watchlist symbols, widget visibility/order, benchmark set, refresh mode).
- Expose CRUD endpoints from a service boundary reachable by frontend (prefer `InvestorProfileService` or a dedicated `DashboardPreferences` module) with strict user scoping.
- Add migration and seed defaults for first-login experience.

Suggested files to create/update:
- `modules/InvestorManagement/services/InvestorProfileService/src/...`
- [appsettings.json](../modules/InvestorManagement/gateway/ApiGateway/appsettings.json)

### Phase 2: Realtime transport layer
- Implement a realtime bridge that consumes `market.quote.updated.*` and publishes to browser clients via WebSocket or SSE.
- Add subscription semantics by symbol list to limit fanout and bandwidth.
- Keep REST polling hooks as fallback mode and for cold-start hydration.

Suggested files to create/update:
- [Program.cs](../modules/InvestorManagement/services/MarketDataService/src/MarketDataService.Api/Program.cs)
- [RabbitMqPublisher.cs](../modules/InvestorManagement/services/MarketDataService/src/MarketDataService.Api/Infrastructure/RabbitMqPublisher.cs)
- New realtime endpoint/hub files under `MarketDataService.Api`.

### Phase 3: Frontend personalization + realtime adoption
- Replace local-only watchlist persistence with server-backed preferences sync (hydrate at login, write-through updates, local optimistic cache).
- Introduce My Dashboard configuration (widget toggles/order and saved symbol groups).
- Add realtime quote client hook (`useMarketQuoteStream`) and integrate into:
  - investor `StockBoard`
  - admin `IntelligenceWatchlistTable`
  - benchmark strip and pulse cards
- Keep graceful fallback to polling when stream unavailable.

Suggested files to create/update:
- [use-watchlist.ts](../smartfund-frontend/src/features/market-data/watchlist/use-watchlist.ts)
- `smartfund-frontend/src/features/market-data/queries/...`
- [dashboard/page.tsx](../smartfund-frontend/src/app/(protected)/dashboard/page.tsx)
- [admin/market/page.tsx](../smartfund-frontend/src/app/(admin)/admin/market/page.tsx)

### Phase 4: Authorization, reliability, and observability
- Split market route policies into investor-safe read scope vs finance-admin write/override scope.
- Add stream connection metrics, quote lag metrics, dropped-message counters, and alerting.
- Add integration tests for subscription authorization and symbol-scoped delivery.

Suggested files to create/update:
- [appsettings.json](../modules/InvestorManagement/gateway/ApiGateway/appsettings.json)
- `modules/InvestorManagement/services/MarketDataService/test/...`
- `smartfund-frontend/src/features/market-data/...`

## Acceptance Criteria
- Quote updates appear on dashboard within target latency (for example, less than 2 seconds from provider ingest in normal load).
- User watchlist/widgets/layout persist across logout/login and across devices.
- Dashboard remains functional with fallback polling if realtime channel is unavailable.
- Authorization prevents non-admin users from write/override operations while allowing permitted market reads.

## Delivery Sequence Recommendation
1. Personalization data model + API first.
2. Realtime bridge + stream endpoint second.
3. Frontend realtime integration and dashboard personalization UX third.
4. Hardening (auth split, tests, observability) last before rollout.
