# Fund Balance Service

## Overview

ASP.NET Core minimal API service for **internal fund certificate ledger** (member ownership units), **investor wallet balances** (credited from confirmed payments), admin fund flows, and valuation preview helpers.

## Technology Stack

- **Framework**: ASP.NET Core 10 minimal APIs
- **Database**: PostgreSQL + Dapper (`fund_balance` schema, created at startup)
- **Events**: RabbitMQ consumer for `payments.deposit.confirmed` (wallet credit)

## Configuration

- **`CertificateLedger`** ([appsettings.json](src/FundBalanceService.Api/appsettings.json))
  - `AllowInvestorDirectIssuanceRedemption` — when `false` (default), investor `POST` issuance/redemption is rejected; investors submit **certificate requests** instead.
  - `RequireWalletBalanceOnIssuanceApprove` — when `true` (production default), approving an **issuance** request requires wallet balance ≥ request amount (same currency). Development profile may set this to `false` in [appsettings.Development.json](src/FundBalanceService.Api/appsettings.Development.json).

## REST API (excerpt)

Gateway exposes investor routes under `/api/fund-balance/v1/...` (rewritten to `/api/funds/...` on the service).

### Investor (authenticated)

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/funds/balances/summary` | Wallet summary per currency |
| GET | `/api/funds/balances/transactions` | Wallet credit history |
| GET | `/api/funds/certificates/positions/me` | Position for `fundId` + **total fund units** + **ownership %** |
| GET | `/api/funds/certificates/positions/me/all` | All funds where the investor has a position row |
| GET | `/api/funds/certificates/movements/me` | Certificate movements |
| POST | `/api/funds/certificates/requests` | Submit issuance/redemption request (pending approval) |
| POST | `/api/funds/certificates/issuance` | Direct issuance (only if `AllowInvestorDirectIssuanceRedemption` is `true`) |
| POST | `/api/funds/certificates/redemption` | Direct redemption (same flag) |

### Admin / specialist (`/api/admin/funds/...`)

| Method | Path | Description |
|--------|------|-------------|
| GET | `/summary`, `/flows`, `/net-flows-overview` | Fund admin views |
| POST | `/certificates/requests` | Create request on behalf of investor |
| GET | `/certificates/requests` | List requests |
| POST | `/certificates/requests/{id}/approve` | Approve → posts ledger movement (optional wallet check) |
| POST | `/certificates/requests/{id}/reject` | Reject |
| GET | `/certificates/positions` | Position for `investorId` + `fundId` (includes ownership fields) |
| GET | `/certificates/movements` | Movements |
| GET | `/certificates/cap-table` | Paged holders + ownership % for a `fundId` |
| GET | `/certificates/ledger-reconciliation` | Compare sum(positions) vs net movements per fund |

## Database (implemented)

- `investor_wallet_credits`, `investor_wallet_balances`
- `investor_certificate_positions`, `certificate_movements`
- `certificate_requests` (includes optional `reference_id`, e.g. payment id)
- `fund_flows`, `fund_admin_summaries` (admin summaries / placeholders)

## Events

- **Subscribes**: `payments.deposit.confirmed` → credits `investor_wallet_balances` (payload may include optional `fundId`, `purpose`; wallet credit ignores fund for now).
- **Publishes**: `fund.nav.calculated.{fundId}` from valuation preview.

## Tests

```bash
dotnet test modules/InvestorManagement/services/FundBalanceService/tests/FundBalanceService.Api.Tests/FundBalanceService.Api.Tests.csproj
```

Ownership math is covered by unit tests; use **ledger-reconciliation** API for operational checks against PostgreSQL.
