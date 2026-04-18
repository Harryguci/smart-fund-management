# NAV Auto-Calculation (UC1) Implementation Plan

## Overview
This document details the implementation plan for UC1 - Automated NAV Calculation, a core accounting use case described in [Business Specification](nav_auto.md). The goal is to build a fast, reliable, and auditable service that computes Net Asset Value per share (NAV/CCQ) automatically within the SFMS platform.

## Current Implementation Status
- **Phase 1 (Domain Modeling & Database Design)**: ✅ Completed (entities defined).
- **Phase 2 (Core Calculation Service)**: ✅ Completed (service interfaces and implementation ready).
- **Phase 3 (API Layer)**: ✅ Completed (API controllers added under `/api/accounting/`).
- **Phase 4 (Frontend Integration)**: ✅ Completed (frontend page for NAV calculation added).
- **Phase 5 (Background Processing & Automation)**: 📋 Pending.
- **Phase 6 (Testing Strategy)**: 📋 Pending.

## Architectural Context
The NAV calculation will be implemented as part of the **Core Platform (ABP .NET 10)** inside the **Accounting & Valuation** module. It will leverage existing infrastructure:
- **MarketDataService** (minimal API) for latest security prices.
- **Redis** cache for price lookups to reduce latency and external calls.
- **PostgreSQL** for storing portfolio holdings, liabilities, share counts, and NAV results.
- **RabbitMQ** (optional) for event‑driven notifications (e.g., NAV calculation completed).

## Phase 1: Domain Modeling & Database Design
### New Entities (in `AccountingService.Domain.Accounting`)
All domain entities reside under `modules/Accounting/services/AccountingService/src/AccountingService.Domain/Accounting/`.

- **Fund**: represents a fund with share classes.
  - Properties: `Id` (Guid), `Code` (string), `Name` (string), `Currency` (string), `IsActive` (bool), `ShareClasses` (ICollection<FundShareClass>).
- **FundShareClass**: each share class (CCQ) has outstanding shares, currency, initial NAV.
  - Properties: `Id` (Guid), `FundId` (Guid), `Fund` (navigation), `ClassCode` (string), `ClassName` (string), `Currency` (string), `InitialNav` (decimal), `OutstandingShares` (long), `EffectiveDate` (DateTime), `IsActive` (bool).
- **Holding**: daily position of a security (stock, bond, cash) for a fund.
  - Properties: `Id` (Guid), `FundId` (Guid), `Fund` (navigation), `SecuritySymbol` (string), `SecurityType` (string), `Quantity` (decimal), `CostBasis` (decimal?), `HoldingDate` (DateTime).
- **Liability**: accruals for fees, expenses, taxes.
  - Properties: `Id` (Guid), `FundId` (Guid), `Fund` (navigation), `LiabilityType` (string), `Amount` (decimal), `Currency` (string), `AccruedDate` (DateTime), `DueDate` (DateTime?), `Status` (string).
- **MarketPrice**: cached closing prices (or real‑time) with effective date.
  - Properties: `Id` (Guid), `Symbol` (string), `Price` (decimal), `Currency` (string), `Source` (string), `EffectiveDate` (DateTime), `RetrievedAt` (DateTime).
- **NavCalculation**: snapshot of inputs, results, status, and audit trail.
  - Properties: `Id` (Guid), `FundId` (Guid), `Fund` (navigation), `CalculationDate` (DateTime), `Status` (string), `TotalAssets` (decimal), `TotalLiabilities` (decimal), `OutstandingShares` (long), `NavPerShare` (decimal), `CalculatedAt` (DateTime), `DetailsJson` (string?).

### Database Migrations
- Create tables in the core platform's database (`SmartFundManagementSystemApplication`).
- Seed initial data for development and testing.

## Phase 2: Core Calculation Service
### Service: `NavCalculatorService`
- **Method**: `CalculateNavAsync(DateTime tradingDate, Guid fundId)`
- **Algorithm**:
  1. **Fetch holdings** for the fund on the given date.
  2. **Retrieve market prices** for each security (via `IMarketPriceProvider`). If a price is missing, fall back to the most recent cached price and log a warning.
  3. **Sum assets** = Σ(quantity × price) + cash + receivables.
  4. **Sum liabilities** = Σ(fees, taxes, payables) from the liability table.
  5. **Get total outstanding shares** from the `FundShareClass` for that date.
  6. Compute **NAV per share** = (Total Assets – Total Liabilities) / Total Shares.
  7. Handle **edge cases**:
     - Zero outstanding shares (new fund): use configured initial NAV (e.g., 10,000 VNĐ).
     - Missing price for a significant holding: raise a validation exception and halt calculation (as per spec).

### Price Provider Abstraction
- Interface `IMarketPriceProvider` with implementation that calls the existing MarketDataService HTTP API (or uses Redis cache).
- Cache prices in Redis with a sliding expiration to avoid redundant external calls.

## Phase 3: API Layer
### New API Controllers (under `/api/accounting/`)
- `POST /api/accounting/nav/calculate` – triggers NAV calculation for a specific fund and date.
- `GET /api/accounting/nav/results` – retrieves historical NAV results with filtering.
- `GET /api/accounting/nav/results/{id}/details` – returns the detailed breakdown (assets, liabilities, shares) of a particular calculation.

### Authorization
- Only users with the `Accounting` or `FundOperation` role can invoke the calculation endpoints.

## Phase 4: Frontend Integration
### New Page: `AccountingNavDashboard`
- Located at `/accounting/nav` (inside the admin portal).
- UI components:
  - Date picker for trading date.
  - Fund selector (dropdown).
  - “Calculate NAV” button that calls the API and shows a loading indicator.
  - Data‑grid display of the resulting NAV breakdown (assets, liabilities, share count, NAV per share).
  - Action to save the preliminary result (triggers API call to store in DB).
- Real‑time validation warnings for missing market data (displayed as red alerts).

### State Management
- Use React Query (`@tanstack/react-query`) for server‑state (NAV results).
- Form handling with React Hook Form.

## Phase 5: Background Processing & Automation
### Scheduled NAV Calculation
- Use ABP’s `BackgroundWorker` to run a daily calculation at a configurable time (e.g., after market close).
- The job will automatically fetch the latest market data, compute NAV for all active funds, and store results.

### Events & Notifications
- Publish `NavCalculationCompletedEvent` via RabbitMQ for other services (e.g., Reporting, Compliance) to react.
- Optionally send internal notifications to accountants via the existing NotificationService.

## Phase 6: Testing Strategy
### Unit Tests
- `NavCalculatorService` unit tests with mocked price providers and sample holdings.
- Edge‑case tests: zero shares, missing prices, negative liabilities.

### Integration Tests
- Full API flow using `WebApplicationFactory`.
- Database integration with test‑specific seed data.

### End‑to‑End Tests
- Frontend Cypress tests covering the “Calculate → Display → Save” user journey.

## Dependencies & Integration Points
1. **MarketDataService** – must be running and accessible (HTTP).
2. **Redis** – required for price caching.
3. **Existing Fund & Portfolio data** – assumed to be populated via the core platform’s portfolio management module.

## Timeline Estimates (Person‑Days)
- **Phase 1**: 2 days
- **Phase 2**: 3 days
- **Phase 3**: 2 days
- **Phase 4**: 3 days
- **Phase 5**: 2 days
- **Phase 6**: 2 days
**Total**: ~14 person‑days for a single developer.

## Success Metrics
- Calculation completes under 5 seconds for a typical fund (100–500 holdings).
- 100% audit trail: every NAV result can be traced back to its constituent prices and quantities.
- UI provides clear feedback for missing data, preventing silent errors.

---

*This plan is a living document and may be updated as the implementation progresses.*
