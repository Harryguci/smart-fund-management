# AuditService

## What it is

Minimal **ASP.NET Core (.NET 10)** API that stores and queries admin-focused audit events in PostgreSQL (`sfms_audit`). It uses **Dapper** for data access and **JWT bearer** authentication with the same finance-admin roles as the API gateway.

Shared libraries for cross-service ingest:

- [`SmartFund.Audit.Contracts`](../SmartFund.Audit.Contracts/) — `AuditRecordRequest`, `AuditEntityType`, `AuditIngestMetadata`, header/path constants
- [`SmartFund.Audit.Ingest`](../SmartFund.Audit.Ingest/) — `IAuditIngestClient` + `AddAuditIngest(configuration)` HTTP client

This is **not** an ABP-hosted service; older docs that mention ABP-only stacks describe a possible future direction, not the current codebase.

## Endpoints

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| GET | `/api/audit/stream` | JWT + finance roles | Query audit log with optional filters |
| POST | `/api/audit/log` | JWT + finance roles | Insert audit entry; **actor `userId` / `userName` are taken from JWT claims when present** |
| GET | `/health` | None | Liveness |
| GET | `/health/ready` | None | Readiness (PostgreSQL connectivity) |
| POST | `/api/internal/audit/log` | `X-Internal-Audit-Key` | Service-to-service ingest — **only registered when `InternalAudit:ApiKey` is non-empty** |

### Stream query parameters (all optional)

- `fromDate`, `toDate` — timestamps; date-only values (`YYYY-MM-DD`) are normalized to UTC day boundaries, and `toDate` is inclusive for that day
- `actor` (substring match across `userId` and `userName`)
- `userId`, `action` (substring, case-insensitive), `entityType` (`fund`, `investor`, …), `entityId`
- `result` (substring, case-insensitive)
- `limit` — page size, **1–500** (default **200** in the API when omitted)  
- `offset` — paging offset (default **0**)

JSON responses use **camelCase** and **string enums** for `entityType` to match `smartfund-frontend` admin types.

## Configuration

### AuditService

- `ConnectionStrings:Default` — Npgsql connection string (database `sfms_audit`, schema `audit` via server `search_path` when using [`init-databases.sql`](../../infrastructure/scripts/init-databases.sql)).
- `Authentication:JwtBearer` — authority, audience, validation flags (align with IdentityService).
- `InternalAudit:ApiKey` — shared secret for `/api/internal/audit/log`. Leave empty to disable that route.

### Producer services (Compliance, Payment, …)

- `AuditService:BaseUrl` — e.g. `http://sfms-audit-service:8080`
- `AuditService:InternalApiKey` — must match AuditService `InternalAudit:ApiKey`

Register in `Program.cs`:

```csharp
builder.Services.AddAuditIngest(configuration);
```

Correlation: producers may send `X-Correlation-Id`; ingest client forwards it. AuditService echoes `X-Correlation-Id` on internal ingest responses.

## Database

The `audit_logs` table is created in [`modules/InvestorManagement/infrastructure/scripts/init-databases.sql`](../../infrastructure/scripts/init-databases.sql) under `sfms_audit` (indexes on `timestamp`, `user_id`, `entity_type`+`entity_id`, `action`).

## Gateway

The API gateway routes **`/api/audit/{**catch-all}`** to this service with policy **`FinanceAdminOnly`** (roles: `FinanceSpecialist`, `Backoffice`, `Admin`, `admin`). Internal ingest is **not** exposed through the gateway.

## Cross-service producers (HTTP)

| Service | Trigger | Action | Entity |
|---------|---------|--------|--------|
| **ComplianceService** | `POST /api/admin/compliance/breaches/{id}/actions` | `ComplianceBreach.{Approve\|Reject\|Investigating}` | `compliance` / breach id |
| **PaymentService** | Deposit confirmed (wallet credit) | `Payment.DepositConfirmed` | `transaction` / transaction id |

Failures in ingest are logged and do not fail the originating business operation.

## Local development

```bash
dotnet run --project src/AuditService.Api/AuditService.Api.csproj
```

Ensure PostgreSQL has run the init script (or applied equivalent DDL) and JWT settings point at a running IdentityService.

## Tests

```bash
dotnet test tests/AuditService.Api.Tests/AuditService.Api.Tests.csproj
dotnet test ../SmartFund.Audit.Contracts/tests/SmartFund.Audit.Contracts.Tests/SmartFund.Audit.Contracts.Tests.csproj
dotnet test ../SmartFund.Audit.Ingest/tests/SmartFund.Audit.Ingest.Tests/SmartFund.Audit.Ingest.Tests.csproj
```

## Docker

Build context: this folder (`Dockerfile`).

- `InternalAudit__ApiKey` — enables internal ingest when set.
- Producer services: `AuditService__BaseUrl`, `AuditService__InternalApiKey` (see `docker-compose.yml`).

## Future (not implemented here)

- RabbitMQ event consumers from other microservices  
- ABP / EF Core migration, gRPC APIs, Timescale hypertables  
- Cold retention / archival jobs  
