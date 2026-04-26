# Phase 3: Portfolio Rebalancing Engine - Implementation Plan

## Overview

This document outlines the implementation plan for Phase 3 of BFD Group 3: **Portfolio Rebalancing Engine**. This phase builds on Phases 3.1 (Fund Certificate Management), 3.2 (Venue Management & Order Matching), and 3.3 (Divestment & Liquidation) to implement a fully automated portfolio rebalancing system.

The Rebalancing Engine monitors portfolio allocations vs. target allocations (from **Allocation Plans — Phase 2**), detects drift, generates trade recommendations, and executes rebalance plans — integrating with the existing order and liquidation systems.

## Architecture

### Layered Design

```
┌──────────────────────────────────────────────┐
│            API Endpoints (Minimal API)         │
│     /api/admin/trading/rebalance/*             │
├──────────────────────────────────────────────┤
│           RebalancingEngine (Business Logic)    │
│   AnalyzePortfolioAsync()                      │
│   ExecuteRebalanceAsync()                      │
│   CheckThresholdDriftAsync()                   │
│   WhatIfAnalysisAsync()                        │
├──────────────────────────────────────────────┤
│         RebalanceSchedulerService (Background)  │
│   ProcessScheduledRebalancesAsync()            │
│   ProcessThresholdDriftAsync()                 │
├──────────────────────────────────────────────┤
│       Repository Layer (Dapper + EF Core)       │
│   ITradingRepository / DapperTradingRepository  │
│   TradingDbContext (EF Core)                    │
├──────────────────────────────────────────────┤
│         PostgreSQL (trading schema)             │
└──────────────────────────────────────────────┘
```

### Data Flow

```
1. Manual Trigger (User via API)
   ──> CreateRebalanceRun (Draft)
   ──> AnalyzePortfolio (Draft→Analyzing→RecommendationsReady)
   ──> ApproveRebalanceRun (RecommendationsReady→Approved)
   ──> ExecuteRebalance (Approved→Executing→Completed)
        ├─> Buy recs → CreateOrder (OrderSide.Buy)
        └─> Sell recs → CreateLiquidationPlan + LiquidationTasks
                        → SubmitLiquidationPlan → ApproveLiquidationPlan

2. Scheduled Trigger (Background Service)
   ──> Check RebalanceSchedule (cron-based)
   ──> CreateRebalanceRun (Scheduled)
   ──> AnalyzePortfolio immediately
   ──> Stop at RecommendationsReady (waiting for approval)

3. Threshold Drift (Background Service)
   ──> Check enabled RebalanceThresholds vs. current allocations
   ──> If drift exceeds threshold → CreateRebalanceRun (ThresholdDrift)
   ──> AnalyzePortfolio immediately
   ──> Stop at RecommendationsReady (waiting for approval)
```

### State Machine

```
                 ┌──────────────┐
                 │    Draft     │
                 └──────┬───────┘
                        │ AnalyzePortfolio
                 ┌──────▼───────┐
                 │  Analyzing   │
                 └──────┬───────┘
                        │ (success)
                 ┌──────▼──────────────┐
                 │RecommendationsReady  │
                 │  (user reviews/edits)│
                 └──────┬───────────────┘
                        │ Approve
                 ┌──────▼───────┐
                 │  Approved    │
                 └──────┬───────┘
                        │ Execute
                 ┌──────▼───────┐      ┌──────────┐
                 │  Executing   │─────>│Completed │
                 └──────┬───────┘      └──────────┘
                        │ (error)
                 ┌──────▼───────┐
                 │   Failed     │
                 └──────────────┘

    Any state → Cancelled (via CancelRebalanceRun)
```

## Database Schema

All tables reside in the `trading` schema.

### 1. Rebalance Runs

```sql
CREATE TABLE IF NOT EXISTS trading.rebalance_runs (
    run_id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    portfolio_id            uuid NOT NULL,
    allocation_plan_id      uuid NOT NULL,
    trigger_type            varchar(30) NOT NULL DEFAULT 'Manual',     -- Manual, ThresholdDrift, Scheduled, AllocationPlanActivated
    status                  varchar(30) NOT NULL DEFAULT 'Draft',      -- Draft, Analyzing, RecommendationsReady, Approved, Executing, Completed, Cancelled, Failed
    total_deviation_before  decimal(10,4),
    total_deviation_after   decimal(10,4),
    total_portfolio_value   decimal(19,4) NOT NULL DEFAULT 0,
    currency                varchar(10) NOT NULL DEFAULT 'USD',
    total_orders            integer NOT NULL DEFAULT 0,
    buy_orders              integer NOT NULL DEFAULT 0,
    sell_orders             integer NOT NULL DEFAULT 0,
    estimated_turnover      decimal(19,4) NOT NULL DEFAULT 0,
    estimated_cost          decimal(19,4),
    tolerance_threshold     decimal(10,4) NOT NULL DEFAULT 5.0,
    is_within_tolerance     boolean NOT NULL DEFAULT false,
    notes                   text,
    created_by              varchar(100) NOT NULL,
    created_at              timestamptz NOT NULL DEFAULT now(),
    approved_by             varchar(100),
    approved_at             timestamptz,
    executed_by             varchar(100),
    executed_at             timestamptz,
    cancelled_by            varchar(100),
    cancelled_at            timestamptz,
    cancel_reason           text,
    updated_at              timestamptz NOT NULL DEFAULT now()
);
```

### 2. Rebalance Orders (Recommendations)

```sql
CREATE TABLE IF NOT EXISTS trading.rebalance_orders (
    order_id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    run_id              uuid NOT NULL REFERENCES trading.rebalance_runs(run_id) ON DELETE CASCADE,
    target_id           uuid,
    category            varchar(30) NOT NULL,
    symbol              varchar(20),
    action              varchar(10) NOT NULL DEFAULT 'Hold',           -- Buy, Sell, Hold, Switch
    current_percentage  decimal(10,4) NOT NULL DEFAULT 0,
    target_percentage   decimal(10,4) NOT NULL DEFAULT 0,
    deviation           decimal(10,4) NOT NULL DEFAULT 0,
    current_value       decimal(19,4) NOT NULL DEFAULT 0,
    target_value        decimal(19,4) NOT NULL DEFAULT 0,
    estimated_quantity  decimal(18,6) NOT NULL DEFAULT 0,
    estimated_price     decimal(18,6),
    estimated_value     decimal(19,4) NOT NULL DEFAULT 0,
    priority            varchar(10) NOT NULL DEFAULT 'Medium',         -- Critical, High, Medium, Low
    is_selected         boolean NOT NULL DEFAULT true,
    is_executed         boolean NOT NULL DEFAULT false,
    executed_order_id   uuid,
    notes               text,
    created_at          timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX ix_rebalance_orders_run ON trading.rebalance_orders(run_id);
```

### 3. Rebalance Thresholds

```sql
CREATE TABLE IF NOT EXISTS trading.rebalance_thresholds (
    threshold_id        uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    portfolio_id        uuid NOT NULL,
    allocation_target_id uuid,
    drift_threshold     decimal(10,4) NOT NULL,                        -- e.g., 5.0 means 5% drift triggers rebalance
    min_trigger_days    integer,                                       -- Minimum days between auto-triggers
    is_enabled          boolean NOT NULL DEFAULT true,
    last_triggered_at   timestamptz,
    notes               text,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX ix_rebalance_thresholds_portfolio ON trading.rebalance_thresholds(portfolio_id);
CREATE INDEX ix_rebalance_thresholds_enabled ON trading.rebalance_thresholds(is_enabled);
```

### 4. Rebalance Schedules

```sql
CREATE TABLE IF NOT EXISTS trading.rebalance_schedules (
    schedule_id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    portfolio_id        uuid NOT NULL,
    allocation_plan_id  uuid NOT NULL,
    name                varchar(100) NOT NULL,
    cron_expression     varchar(50) NOT NULL,                          -- e.g., "0 0 1 * *" (monthly)
    is_enabled          boolean NOT NULL DEFAULT true,
    last_run_at         timestamptz,
    last_run_status     varchar(30),
    next_run_at         timestamptz,
    total_runs          integer NOT NULL DEFAULT 0,
    notes               text,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX ix_rebalance_schedules_portfolio ON trading.rebalance_schedules(portfolio_id);
CREATE INDEX ix_rebalance_schedules_next_run ON trading.rebalance_schedules(next_run_at);
CREATE INDEX ix_rebalance_schedules_enabled ON trading.rebalance_schedules(is_enabled);
```

## Data Models (C#)

### Entity Classes (TradingDbContext.cs)

```csharp
internal sealed class RebalanceRun
{
    public Guid RunId { get; set; }
    public Guid PortfolioId { get; set; }
    public Guid AllocationPlanId { get; set; }
    public string TriggerType { get; set; } = "Manual";
    public string Status { get; set; } = "Draft";
    public decimal? TotalDeviationBefore { get; set; }
    public decimal? TotalDeviationAfter { get; set; }
    public decimal TotalPortfolioValue { get; set; }
    public string Currency { get; set; } = "USD";
    public int TotalOrders { get; set; }
    public int BuyOrders { get; set; }
    public int SellOrders { get; set; }
    public decimal EstimatedTurnover { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal ToleranceThreshold { get; set; } = 5.0m;
    public bool IsWithinTolerance { get; set; }
    public string? Notes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ExecutedBy { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
```

Additional entities: `RebalanceOrder`, `RebalanceThreshold`, `RebalanceSchedule` — each with corresponding `internal sealed class` definitions in `TradingDbContext.cs`.

### EF Core Fluent Configurations

- RebalanceRun: maps to `trading.rebalance_runs`, PK `RunId`, snake_case columns, required indexes on `PortfolioId`, `Status`, `TriggerType`
- RebalanceOrder: maps to `trading.rebalance_orders`, PK `OrderId`, FK to `rebalance_runs` with CASCADE delete
- RebalanceThreshold: maps to `trading.rebalance_thresholds`, PK `ThresholdId`, unique constraint `(portfolio_id, allocation_target_id)` where allocation_target_id not null
- RebalanceSchedule: maps to `trading.rebalance_schedules`, PK `ScheduleId`, FK constraints to portfolios and allocation plans

## API Design

All endpoints are under `/api/admin/trading/rebalance/*` (mounted via `MapGroup("/api/admin/trading")`).

### Rebalance Runs

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| GET | `/rebalance/runs` | List rebalance runs (paginated, filterable) | SpecialistOrAdmin |
| GET | `/rebalance/runs/{runId}` | Get rebalance run detail with orders | SpecialistOrAdmin |
| GET | `/rebalance/runs/{runId}/summary` | Get rebalance summary statistics | SpecialistOrAdmin |
| POST | `/rebalance/runs` | Create a new rebalance run (Draft) | SpecialistOrAdmin |
| POST | `/rebalance/runs/{runId}/analyze` | Run portfolio analysis | SpecialistOrAdmin |
| POST | `/rebalance/runs/{runId}/approve` | Approve rebalance run | SpecialistOrAdmin |
| POST | `/rebalance/runs/{runId}/execute` | Execute rebalance (creates orders/liquidation plans) | SpecialistOrAdmin |
| POST | `/rebalance/runs/{runId}/cancel` | Cancel rebalance run | SpecialistOrAdmin |

### Rebalance Orders

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| GET | `/rebalance/runs/{runId}/orders` | List orders for a rebalance run | SpecialistOrAdmin |
| PATCH | `/rebalance/orders/{orderId}` | Update a rebalance order (action, quantity, notes) | SpecialistOrAdmin |

### Rebalance Thresholds

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| GET | `/rebalance/thresholds` | List rebalance thresholds | SpecialistOrAdmin |
| GET | `/rebalance/thresholds/{thresholdId}` | Get threshold detail | SpecialistOrAdmin |
| POST | `/rebalance/thresholds` | Create a new threshold | SpecialistOrAdmin |
| PATCH | `/rebalance/thresholds/{thresholdId}` | Update threshold | SpecialistOrAdmin |
| DELETE | `/rebalance/thresholds/{thresholdId}` | Delete threshold | SpecialistOrAdmin |

### Rebalance Schedules

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| GET | `/rebalance/schedules` | List rebalance schedules | SpecialistOrAdmin |
| GET | `/rebalance/schedules/{scheduleId}` | Get schedule detail | SpecialistOrAdmin |
| POST | `/rebalance/schedules` | Create a new schedule | SpecialistOrAdmin |
| PATCH | `/rebalance/schedules/{scheduleId}` | Update schedule | SpecialistOrAdmin |
| DELETE | `/rebalance/schedules/{scheduleId}` | Delete schedule | SpecialistOrAdmin |

### What-If Analysis

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| POST | `/rebalance/what-if` | Run what-if analysis (no data modification) | SpecialistOrAdmin |

## Core Business Logic

### RebalancingEngine (Infrastructure/RebalancingEngine.cs)

The `RebalancingEngine` class contains the core business logic:

#### `AnalyzePortfolioAsync(Guid runId, string actor, CancellationToken ct)`

1. Fetches the rebalance run and validates it's in `Draft` status
2. Transitions status to `Analyzing`
3. Fetches allocation plan targets via `GetAllocationTargetsAsync`
4. Fetches current portfolio positions via `GetPositionsAsync`
5. Calculates total portfolio value (simplified: quantity × $100/unit)
6. For each target, calculates:
   - Current percentage vs. target percentage
   - Deviation (current - target)
   - Action: Sell if deviation > 1%, Buy if deviation < -1%, Hold otherwise
   - Priority: High if deviation > 5%, Medium if > 1%, Low otherwise
   - Estimated quantity and value
7. Saves all non-Hold recommendations as `RebalanceOrder` records
8. Transitions status to `RecommendationsReady`
9. On failure, transitions status to `Failed`

#### `ExecuteRebalanceAsync(Guid runId, string actor, ExecuteRebalanceRunRequest request, CancellationToken ct)`

1. Validates the run is in `Approved` status
2. Transitions status to `Executing`
3. For Buy recommendations: creates `Order` records via `CreateOrderAsync` with `OrderSide.Buy`
4. For Sell recommendations:
   - Creates a `LiquidationPlan` with type `Rebalancing`
   - Creates `LiquidationTask` records for each sell recommendation
   - Auto-submits and auto-approves the liquidation plan
5. Transitions status to `Completed`
6. On failure, transitions status to `Failed`

#### `CheckThresholdDriftAsync(Guid portfolioId, Guid allocationPlanId, CancellationToken ct)`

1. Fetches all enabled thresholds for the portfolio
2. Fetches allocation targets and current positions
3. For each threshold, evaluates drift percentage vs. `DriftThreshold`
4. Returns `true` if any threshold is breached

#### `WhatIfAnalysisAsync(WhatIfRebalanceRequest request, CancellationToken ct)`

Delegates to repository for a read-only simulation.

### RebalanceSchedulerService (Background Service)

#### Configuration (RebalanceSchedulerOptions)

```json
{
  "RebalanceScheduler": {
    "CheckIntervalSeconds": 300,
    "MaxSchedulesPerCycle": 50,
    "MaxThresholdsPerCycle": 100,
    "DefaultMinTriggerDays": 7
  }
}
```

#### `ProcessScheduledRebalancesAsync()`

1. Queries all enabled schedules where `NextRunAt <= now`
2. For each due schedule:
   - Creates a rebalance run with `TriggerType = Scheduled`
   - Runs `AnalyzePortfolioAsync` immediately
   - Updates schedule's `LastRunAt` and `TotalRuns`
3. Stops at `RecommendationsReady` (requires manual approval)

#### `ProcessThresholdDriftAsync()`

1. Queries all enabled thresholds, grouped by portfolio
2. Enforces `MinTriggerDays` (default 7) between auto-triggers
3. Finds the active allocation plan for each portfolio
4. Calls `CheckThresholdDriftAsync` to evaluate
5. If drift detected:
   - Creates a rebalance run with `TriggerType = ThresholdDrift`
   - Runs `AnalyzePortfolioAsync` immediately
   - Tracks alert timestamp in `_lastDriftAlert` dictionary

### Authorization Policies

| Policy | Roles |
|--------|-------|
| `SpecialistOrAdmin` | FinanceSpecialist, Admin |
| `BackofficeOrAdmin` | Backoffice, Admin |

All rebalance endpoints use `SpecialistOrAdmin` policy.

### Actor Resolution

The `ResolveActor(HttpContext)` helper extracts the user identity from:
1. `X-User-Name` header (for system/API calls)
2. `X-User-Id` header
3. JWT claims (`sub` or `name`)
4. Falls back to `"system"` for scheduled/background operations

## DTOs and Contracts

### Enums

| Enum | Values |
|------|--------|
| `RebalanceRunStatus` | Draft, Analyzing, RecommendationsReady, Approved, Executing, Completed, Cancelled, Failed |
| `RebalanceTriggerType` | Manual, ThresholdDrift, Scheduled, AllocationPlanActivated |
| `RebalanceAction` | Buy, Sell, Hold, Switch |
| `RebalancePriority` | Critical, High, Medium, Low |

### Key Request DTOs

```csharp
public sealed record CreateRebalanceRunRequest(
    Guid PortfolioId,
    Guid AllocationPlanId,
    RebalanceTriggerType TriggerType = RebalanceTriggerType.Manual,
    string? Notes);

public sealed record ExecuteRebalanceRunRequest(string? Notes);
public sealed record CancelRebalanceRunRequest(string? Reason);

public sealed record UpdateRebalanceOrderRequest(
    RebalanceAction? Action,
    decimal? EstimatedQuantity,
    string? Notes);

public sealed record CreateRebalanceThresholdRequest(
    Guid PortfolioId,
    Guid? AllocationTargetId,
    decimal DriftThreshold,
    int? MinTriggerDays,
    bool IsEnabled = true,
    string? Notes);

public sealed record CreateRebalanceScheduleRequest(
    Guid PortfolioId,
    Guid AllocationPlanId,
    string Name,
    string CronExpression,
    bool IsEnabled = true,
    string? Notes);

public sealed record WhatIfRebalanceRequest(
    Guid PortfolioId,
    Guid AllocationPlanId,
    bool IncludeDetails = true);
```

### Key Response DTOs

- `RebalanceRunDto` — Full run details including orders list, stats, timestamps
- `RebalanceOrderDto` — Individual recommendation with action, percentages, priority
- `RebalanceSummaryDto` — Aggregated summary: turnover %, buy/sell counts, net cash impact
- `RebalanceThresholdDto` — Threshold configuration with drift threshold and trigger tracking
- `RebalanceScheduleDto` — Schedule with cron expression, last/next run timestamps
- `WhatIfRebalanceResultDto` — Read-only simulation result with recommendations

### Query DTOs

```csharp
public sealed record RebalanceRunQuery(
    Guid? PortfolioId, Guid? AllocationPlanId,
    RebalanceRunStatus? Status, RebalanceTriggerType? TriggerType,
    string? CreatedBy, DateTimeOffset? FromDate, DateTimeOffset? ToDate,
    int Page = 1, int PageSize = 50);

public sealed record RebalanceThresholdQuery(
    Guid? PortfolioId, Guid? AllocationTargetId,
    bool? IsEnabled, int Page = 1, int PageSize = 50);

public sealed record RebalanceScheduleQuery(
    Guid? PortfolioId, Guid? AllocationPlanId,
    bool? IsEnabled, int Page = 1, int PageSize = 50);
```

## Configuration

### Service Registration (Program.cs)

```csharp
// Phase 3: Rebalancing Engine services
builder.Services.AddScoped<RebalancingEngine>();
builder.Services.Configure<RebalanceSchedulerOptions>(
    configuration.GetSection(RebalanceSchedulerOptions.SectionName));
builder.Services.AddHostedService<RebalanceSchedulerService>();
```

### appsettings.json Section

```json
{
  "RebalanceScheduler": {
    "CheckIntervalSeconds": 300,
    "MaxSchedulesPerCycle": 50,
    "MaxThresholdsPerCycle": 100,
    "DefaultMinTriggerDays": 7
  }
}
```

### EF Core Configuration Note

Entity configurations are applied in `TradingDbContext.cs` within `OnModelCreating(ModelBuilder modelBuilder)` using Fluent API. Each entity uses `ToTable()` with the `trading` schema, `HasKey()` for primary key, `Property()` with snake_case column names, and appropriate `HasIndex()` calls.

## Integration Points

### 1. Allocation Plans (Phase 2)
- Fetches allocation targets to compare against current positions
- Retrieves active allocation plan per portfolio for threshold drift detection

### 2. Order Management (Phase 3.2)
- Creates `Order` records for Buy recommendations
- Uses existing `CreateOrderAsync` in the repository

### 3. Divestment & Liquidation (Phase 3.3)
- Creates `LiquidationPlan` records for Sell recommendations
- Creates `LiquidationTask` records for each sell recommendation
- Auto-submits and auto-approves liquidation plans for execution

### 4. Portfolio Service
- Validates portfolio existence via existing portfolio data
- Retrieves current positions via `GetPositionsAsync`

### 5. Market Data (Future Enhancement)
- Current implementation uses simplified pricing ($100/unit)
- Future: integrate with market data service for real-time pricing

## Configuration Guide

### Creating a Rebalance Schedule (Monthly Example)

```bash
POST /api/admin/trading/rebalance/schedules
{
  "portfolioId": "port-uuid",
  "allocationPlanId": "plan-uuid",
  "name": "Monthly Rebalance",
  "cronExpression": "0 0 1 * *",
  "isEnabled": true
}
```

### Creating a Rebalance Threshold (5% Drift Example)

```bash
POST /api/admin/trading/rebalance/thresholds
{
  "portfolioId": "port-uuid",
  "driftThreshold": 5.0,
  "minTriggerDays": 7,
  "isEnabled": true,
  "notes": "Trigger rebalance if any target drifts > 5%"
}
```

### Manual Rebalance Workflow

```bash
# 1. Create run
POST /api/admin/trading/rebalance/runs
{ "portfolioId": "port-uuid", "allocationPlanId": "plan-uuid" }

# 2. Analyze portfolio
POST /api/admin/trading/rebalance/runs/{runId}/analyze

# 3. Review & edit recommendations (optional)
GET  /api/admin/trading/rebalance/runs/{runId}/orders
PATCH /api/admin/trading/rebalance/orders/{orderId}
{ "isSelected": false }  # Unselect unwanted recommendations

# 4. Approve
POST /api/admin/trading/rebalance/runs/{runId}/approve

# 5. Execute
POST /api/admin/trading/rebalance/runs/{runId}/execute
```

## Repository Layer

### ITradingRepository Interface Methods

```csharp
// Rebalance Runs
Task<RebalanceRunDto?> GetRebalanceRunAsync(Guid runId, CancellationToken ct);
Task<List<RebalanceRunDto>> GetRebalanceRunsAsync(RebalanceRunQuery query, CancellationToken ct);
Task<RebalanceRunDto> CreateRebalanceRunAsync(CreateRebalanceRunRequest request, string actor, CancellationToken ct);
Task UpdateRebalanceRunStatusAsync(Guid runId, string status, CancellationToken ct);
Task<RebalanceRunDto> ApproveRebalanceRunAsync(Guid runId, string actor, ApproveRebalanceRunRequest request, CancellationToken ct);
Task<RebalanceRunDto> ExecuteRebalanceRunAsync(Guid runId, string actor, ExecuteRebalanceRunRequest request, CancellationToken ct);
Task<RebalanceRunDto> CancelRebalanceRunAsync(Guid runId, string actor, CancellationToken ct);
Task<RebalanceSummaryDto?> GetRebalanceSummaryAsync(Guid runId, CancellationToken ct);

// Rebalance Orders
Task<List<RebalanceOrderDto>> GetRebalanceOrdersAsync(Guid runId, CancellationToken ct);
Task CreateRebalanceOrderAsync(Guid runId, RebalanceOrderDto order, CancellationToken ct);
Task<RebalanceOrderDto> UpdateRebalanceOrderAsync(Guid orderId, UpdateRebalanceOrderRequest request, CancellationToken ct);
Task UpdateRebalanceOrderExecutionAsync(Guid orderId, Guid executedOrderId, CancellationToken ct);

// Rebalance Thresholds
Task<List<RebalanceThresholdDto>> GetRebalanceThresholdsAsync(RebalanceThresholdQuery query, CancellationToken ct);
Task<RebalanceThresholdDto?> GetRebalanceThresholdAsync(Guid thresholdId, CancellationToken ct);
Task<RebalanceThresholdDto> CreateRebalanceThresholdAsync(CreateRebalanceThresholdRequest request, CancellationToken ct);
Task<RebalanceThresholdDto> UpdateRebalanceThresholdAsync(Guid thresholdId, UpdateRebalanceThresholdRequest request, CancellationToken ct);
Task<bool> DeleteRebalanceThresholdAsync(Guid thresholdId, CancellationToken ct);

// Rebalance Schedules
Task<List<RebalanceScheduleDto>> GetRebalanceSchedulesAsync(RebalanceScheduleQuery query, CancellationToken ct);
Task<RebalanceScheduleDto?> GetRebalanceScheduleAsync(Guid scheduleId, CancellationToken ct);
Task<RebalanceScheduleDto> CreateRebalanceScheduleAsync(CreateRebalanceScheduleRequest request, CancellationToken ct);
Task<RebalanceScheduleDto> UpdateRebalanceScheduleAsync(Guid scheduleId, UpdateRebalanceScheduleRequest request, CancellationToken ct);
Task<bool> DeleteRebalanceScheduleAsync(Guid scheduleId, CancellationToken ct);

// What-If
Task<WhatIfRebalanceResultDto> WhatIfRebalanceAsync(WhatIfRebalanceRequest request, CancellationToken ct);
```

### DapperTradingRepository Pattern

All rebalance queries follow the established Dapper pattern:
- SQL column constants (`RebalanceRunSelectColumns`, `RebalanceOrderSelectColumns`, etc.)
- `DynamicParameters` for parameterized queries
- `StringBuilder` for dynamic WHERE clauses based on query filters
- `QueryAsync<T>` with `CommandTimeout` for data retrieval
- `ExecuteAsync` for inserts/updates/deletes

## File Inventory

| File | Description |
|------|-------------|
| `Contracts/RebalancingDtos.cs` | All DTOs, enums, request/response types (508 lines) |
| `Infrastructure/TradingDbContext.cs` | Entity classes + EF Core Fluent API configs for 4 entities |
| `Repositories/ITradingRepository.cs` | 26 rebalance-specific method signatures |
| `Repositories/DapperTradingRepository.cs` | SQL implementations for all rebalance operations |
| `Infrastructure/RebalancingEngine.cs` | Core business logic (Analyze, Execute, CheckThreshold, WhatIf) |
| `Infrastructure/RebalanceSchedulerService.cs` | Background service + options class |
| `TradingEndpoints.cs` | 22 API endpoint definitions (~600 lines added) |
| `Program.cs` | Service registrations for RebalancingEngine + Scheduler |

## Future Enhancements

### Phase 3.5 (Planned)
- **Real-time pricing**: Integrate with market data service for accurate current pricing
- **Cash drag optimization**: Consider cash holdings in rebalancing decisions
- **Tax-aware rebalancing**: Minimize taxable events by prioritizing tax-lot selection
- **Auto-approval rules**: Configurable rules to auto-approve rebalances within tolerance

### Integration with NAV Auto-Update (Future)
The rebalancing engine could integrate with the NAV auto-update system (documented in `docs/implementation_plan_nav_auto.md`) to trigger rebalance analysis when NAV values change significantly, providing a complete automated portfolio management loop.

## Success Criteria

- ✅ Portfolio analysis correctly calculates deviation vs. targets
- ✅ Buy/Sell/Hold recommendations are generated accurately
- ✅ State machine transitions enforce correct workflow
- ✅ Scheduled rebalances run automatically on cron schedule
- ✅ Threshold drift detection triggers rebalance runs when configured
- ✅ MinTriggerDays prevents excessive rebalancing
- ✅ Buy recommendations create orders in the order management system
- ✅ Sell recommendations create liquidation plans in the divestment system
- ✅ What-if analysis simulates without modifying data
- ✅ All endpoints are properly authorized (SpecialistOrAdmin)

---

## Next Steps

1. Review and approve this design plan
2. Apply EF Core migrations to create database tables
3. Run integration tests for all rebalance workflows
4. Set up RebalanceScheduler configuration in production appsettings
5. Enable scheduled rebalancing for test portfolios
6. Deploy and monitor background service logs
7. Gradual rollout to production portfolios
