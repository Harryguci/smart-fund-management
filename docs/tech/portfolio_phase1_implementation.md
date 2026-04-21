# Phase 1 Foundation Enhancement - Implementation Plan

## Overview

This document outlines the implementation plan for Phase 1 of Portfolio & Transaction Management enhancements, focusing on three key areas:

1. **Integrate Compliance Checks** - Pre-trade validation and risk management
2. **Enhance Portfolio Analytics** - ROI/PnL calculations and performance metrics
3. **Watchlist & Research Tools** - Investment research and opportunity screening

## 1. Compliance Check Integration

### 1.1 Design

The compliance system will be integrated at two key points in the order workflow:

1. **Pre-Create Validation** (Optional): Check if order would violate compliance rules before creation
2. **Pre-Submit Validation** (Mandatory): Check compliance before order submission for approval

### 1.2 Architecture

```
TradingService → ComplianceClient → ComplianceService API
       ↓
  RabbitMQ (publish compliance events)
```

### 1.3 Implementation Steps

#### Step 1: Create ComplianceClient

Create `ComplianceClient.cs` similar to `MarketDataClient`:

- Interface: `IComplianceClient`
- Methods: `ValidateOrderAsync`, `CheckPortfolioComplianceAsync`
- HTTP client with retry policies

#### Step 2: Update Order Creation Flow

Modify `CreateOrderAsync` in `DapperTradingRepository`:

- Optional pre-validation flag
- Log compliance check results

#### Step 3: Update Order Submission Flow

Modify `SubmitOrderAsync`:

- Mandatory compliance validation
- Fail submission if compliance violations detected
- Record compliance check ID

#### Step 4: Event Publishing

Extend `RabbitMqPublisher` usage:

- Publish `order.compliance.checked` events
- Publish `order.compliance.violated` events for alerts

#### Step 5: Configuration

Add to `appsettings.json`:

```json
"ComplianceService": {
  "BaseUrl": "http://localhost:5300",
  "EnablePreValidation": true,
  "TimeoutSeconds": 10
}
```

### 1.4 API Contracts

#### Compliance Check Request

```csharp
public record ComplianceCheckRequest(
    Guid PortfolioId,
    string FundId,
    string Symbol,
    string Side, // "Buy" or "Sell"
    decimal Quantity,
    decimal? LimitPrice,
    string OrderType,
    decimal CurrentPrice,
    Dictionary<string, decimal> PortfolioHoldings,
    Dictionary<string, decimal> PortfolioAllocation
);
```

#### Compliance Check Response

```csharp
public record ComplianceCheckResponse(
    bool IsCompliant,
    string CheckId,
    DateTime CheckedAt,
    IReadOnlyList<ComplianceViolation> Violations,
    IReadOnlyList<ComplianceWarning> Warnings
);

public record ComplianceViolation(
    string RuleCode,
    string RuleDescription,
    string Severity, // "Critical", "High", "Medium", "Low"
    decimal CurrentValue,
    decimal LimitValue,
    string Message
);

public record ComplianceWarning(
    string Code,
    string Message,
    string Severity
);
```

## 2. Portfolio Analytics Enhancement

### 2.1 Design

Add performance metrics calculation to portfolio valuation and positions endpoints.

### 2.2 Implementation Steps

#### Step 1: Create Portfolio Analytics Service

Create `PortfolioAnalyticsService.cs`:

- Methods: `CalculatePerformanceMetrics`, `CalculatePnL`, `CalculateROI`
- Time-weighted and money-weighted returns
- Benchmark comparison

#### Step 2: Extend Portfolio Valuation

Enhance `PreviewPortfolioValuation` endpoint:

- Add performance metrics to response
- Include: Current value, cost basis, unrealized PnL, ROI, daily change

#### Step 3: Create Performance Endpoints

Add new endpoints:

- `GET /api/admin/trading/portfolios/{portfolioId}/performance`
- `GET /api/admin/trading/portfolios/{portfolioId}/performance/history`
- `GET /api/admin/trading/portfolios/{portfolioId}/holdings/analytics`

#### Step 4: Database Extensions

Add tables for performance tracking:

```sql
CREATE TABLE IF NOT EXISTS trading.portfolio_performance_snapshots (
    snapshot_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    portfolio_id uuid NOT NULL REFERENCES trading.portfolios(portfolio_id) ON DELETE CASCADE,
    snapshot_date date NOT NULL,
    total_value decimal NOT NULL,
    cash_value decimal NOT NULL,
    positions_value decimal NOT NULL,
    cost_basis decimal NOT NULL,
    unrealized_pnl decimal NOT NULL,
    realized_pnl decimal NOT NULL,
    roi_1d decimal,
    roi_1w decimal,
    roi_1m decimal,
    roi_ytd decimal,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE(portfolio_id, snapshot_date)
);

CREATE INDEX ix_portfolio_performance_portfolio_date
ON trading.portfolio_performance_snapshots(portfolio_id, snapshot_date DESC);
```

### 2.3 Analytics Metrics

#### Core Metrics

1. **Unrealized PnL**: Current value - Cost basis
2. **Realized PnL**: Sum of closed position profits
3. **ROI (Return on Investment)**: (Current value - Cost basis) / Cost basis
4. **Time-weighted Return**: Geometric linking of periodic returns
5. **Sharpe Ratio**: Risk-adjusted return (future enhancement)

#### Position-level Metrics

1. **Position Cost Basis**: Average cost × Quantity
2. **Position Market Value**: Current price × Quantity
3. **Position Unrealized PnL**: Market value - Cost basis
4. **Position Weight**: Position value / Total portfolio value

## 3. Watchlist & Research Tools

### 3.1 Design

Create a watchlist system for tracking securities and research notes.

### 3.2 Implementation Steps

#### Step 1: Database Schema

```sql
CREATE TABLE IF NOT EXISTS trading.watchlists (
    watchlist_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id varchar(100) NOT NULL,
    name varchar(100) NOT NULL,
    description text,
    is_public boolean NOT NULL DEFAULT false,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE(user_id, name)
);

CREATE TABLE IF NOT EXISTS trading.watchlist_items (
    item_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    watchlist_id uuid NOT NULL REFERENCES trading.watchlists(watchlist_id) ON DELETE CASCADE,
    symbol varchar(20) NOT NULL,
    added_at timestamptz NOT NULL DEFAULT now(),
    notes text,
    target_price decimal,
    stop_price decimal,
    priority integer NOT NULL DEFAULT 0,
    status varchar(20) NOT NULL DEFAULT 'Watching', -- 'Watching', 'Buy', 'Hold', 'Sell', 'Avoid'
    added_reason text,
    UNIQUE(watchlist_id, symbol)
);

CREATE TABLE IF NOT EXISTS trading.research_notes (
    note_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id varchar(100) NOT NULL,
    symbol varchar(20) NOT NULL,
    title varchar(200) NOT NULL,
    content text NOT NULL,
    note_type varchar(50) NOT NULL, -- 'Analysis', 'News', 'Event', 'Earnings', 'Rating'
    sentiment varchar(20), -- 'Bullish', 'Bearish', 'Neutral'
    source_url varchar(500),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX ix_watchlists_user_id ON trading.watchlists(user_id);
CREATE INDEX ix_watchlist_items_watchlist_id ON trading.watchlist_items(watchlist_id);
CREATE INDEX ix_research_notes_user_symbol ON trading.research_notes(user_id, symbol);
CREATE INDEX ix_research_notes_created_at ON trading.research_notes(created_at DESC);
```

#### Step 2: API Endpoints

Create `WatchlistEndpoints.cs`:

- `GET /api/admin/trading/watchlists` - List user's watchlists
- `POST /api/admin/trading/watchlists` - Create watchlist
- `GET /api/admin/trading/watchlists/{watchlistId}` - Get watchlist details
- `POST /api/admin/trading/watchlists/{watchlistId}/items` - Add symbol to watchlist
- `DELETE /api/admin/trading/watchlists/{watchlistId}/items/{symbol}` - Remove from watchlist
- `GET /api/admin/trading/research/notes` - List research notes
- `POST /api/admin/trading/research/notes` - Create research note

#### Step 3: Integration with Market Data

Enhance watchlist responses with real-time market data:

- Current price and daily change
- Volume and market cap
- Key ratios (P/E, P/B, Dividend yield)

#### Step 4: Integration with AI Intelligence

- Link to sentiment analysis for watched symbols
- AI-generated insights for research notes
- Automated watchlist suggestions based on portfolio

## Implementation Sequence

### Week 1: Compliance Integration

1. Create ComplianceClient and configuration
2. Implement pre-submit compliance validation
3. Add event publishing for compliance checks
4. Basic integration testing

### Week 2: Portfolio Analytics

1. Create PortfolioAnalyticsService
2. Extend portfolio valuation with performance metrics
3. Implement performance snapshotting
4. Create performance history endpoints

### Week 3: Watchlist Foundation

1. Implement database schema
2. Create basic watchlist CRUD endpoints
3. Add market data integration to watchlist responses

### Week 4: Advanced Features & Integration

1. Research notes functionality
2. AI integration for watchlist insights
3. Advanced analytics (benchmarks, risk metrics)
4. End-to-end testing and refinement

## Testing Strategy

### Unit Tests

- ComplianceClient unit tests
- PortfolioAnalyticsService calculations
- Watchlist repository tests

### Integration Tests

- Order submission with compliance validation
- Portfolio valuation with analytics
- Watchlist CRUD operations

### End-to-End Tests

- Complete order workflow with compliance
- Portfolio performance tracking over time
- Watchlist to order creation flow

## Dependencies

### Internal Services

1. **ComplianceService** - Must be running for compliance checks
2. **MarketDataService** - Required for real-time pricing
3. **AI Intelligence** - Optional for advanced insights

### External Dependencies

1. **RabbitMQ** - For event publishing
2. **PostgreSQL** - Database for new tables
3. **Redis** - Optional caching for watchlist data

## Configuration Updates

### appsettings.json Additions

```json
{
  "PortfolioAnalytics": {
    "SnapshotCron": "0 0 20 * * *", // Daily at 8 PM
    "PerformanceHistoryDays": 365,
    "BenchmarkSymbol": "SPY"
  },
  "Watchlist": {
    "MaxWatchlistsPerUser": 10,
    "MaxSymbolsPerWatchlist": 50,
    "MarketDataRefreshSeconds": 30
  },
  "ComplianceService": {
    "BaseUrl": "http://localhost:5300",
    "EnablePreValidation": true,
    "TimeoutSeconds": 10,
    "RetryCount": 3
  }
}
```

## Monitoring & Observability

### Metrics to Track

1. Compliance check latency and success rate
2. Portfolio valuation calculation time
3. Watchlist API response times
4. Order submission success/failure rates

### Logging

- Compliance validation results
- Performance calculation errors
- Watchlist operation audits

### Alerts

- Compliance service downtime
- High latency in portfolio valuation
- Watchlist API errors

## Success Criteria

### Phase 1 Completion

1. ✅ Orders are validated against compliance rules before submission
2. ✅ Portfolio valuation includes performance metrics (PnL, ROI)
3. ✅ Users can create and manage watchlists
4. ✅ Research notes can be created and associated with symbols
5. ✅ All new features are covered by tests
6. ✅ Documentation is updated for new endpoints

### Performance Targets

1. Compliance checks complete in < 500ms
2. Portfolio valuation with analytics in < 1s
3. Watchlist operations in < 200ms
4. 99.9% API availability for new endpoints
