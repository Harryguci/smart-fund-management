# Phase 3.1: Internal Fund Certificate Management - Implementation Plan

## Overview

This document outlines the implementation plan for Phase 3.1 of BFD Group 3: Internal Fund Certificate Management. This phase focuses on implementing BFD 3.2 functionality for managing internal fund certificate transfers within the fund management system.

## Business Context

Internal fund certificates represent ownership units within the fund. These certificates can be:

- Issued to investors (creation of new units)
- Redeemed by investors (cancellation of units)
- Transferred between internal accounts (rebalancing between portfolios)

## Scope

### In Scope

1. Database schema for fund certificate transfers and balances
2. API endpoints for certificate transfer workflows
3. Business logic for transfer validation and processing
4. Integration with portfolio management
5. Audit trail and compliance tracking

### Out of Scope (Future Phases)

1. Integration with external custody systems
2. Tax lot accounting for certificates
3. Dividend distribution tracking
4. Complex multi-leg transfers

## Database Schema

### 1. Fund Certificate Types Table

```sql
CREATE TABLE IF NOT EXISTS trading.fund_certificate_types (
    type_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    fund_id varchar(50) NOT NULL,
    certificate_code varchar(20) NOT NULL,
    certificate_name varchar(100) NOT NULL,
    currency varchar(10) NOT NULL DEFAULT 'USD',
    unit_nav decimal(18, 6) NOT NULL DEFAULT 1.0,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE(fund_id, certificate_code)
);

CREATE INDEX ix_fund_certificate_types_fund ON trading.fund_certificate_types(fund_id);
CREATE INDEX ix_fund_certificate_types_active ON trading.fund_certificate_types(is_active);
```

### 2. Fund Certificate Balances Table

```sql
CREATE TABLE IF NOT EXISTS trading.fund_certificate_balances (
    balance_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    portfolio_id uuid NOT NULL REFERENCES trading.portfolios(portfolio_id) ON DELETE CASCADE,
    certificate_type_id uuid NOT NULL REFERENCES trading.fund_certificate_types(type_id) ON DELETE RESTRICT,
    quantity decimal(18, 6) NOT NULL DEFAULT 0.0,
    available_quantity decimal(18, 6) NOT NULL DEFAULT 0.0,
    pending_in_quantity decimal(18, 6) NOT NULL DEFAULT 0.0,
    pending_out_quantity decimal(18, 6) NOT NULL DEFAULT 0.0,
    last_valuation_date date,
    last_valuation_price decimal(18, 6),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE(portfolio_id, certificate_type_id)
);

CREATE INDEX ix_fund_certificate_balances_portfolio ON trading.fund_certificate_balances(portfolio_id);
CREATE INDEX ix_fund_certificate_balances_certificate ON trading.fund_certificate_balances(certificate_type_id);
```

### 3. Fund Certificate Transfers Table

```sql
CREATE TABLE IF NOT EXISTS trading.fund_certificate_transfers (
    transfer_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    transfer_type varchar(20) NOT NULL, -- 'ISSUANCE', 'REDEMPTION', 'INTERNAL_TRANSFER'
    certificate_type_id uuid NOT NULL REFERENCES trading.fund_certificate_types(type_id) ON DELETE RESTRICT,
    source_portfolio_id uuid REFERENCES trading.portfolios(portfolio_id) ON DELETE RESTRICT,
    target_portfolio_id uuid REFERENCES trading.portfolios(portfolio_id) ON DELETE RESTRICT,
    quantity decimal(18, 6) NOT NULL,
    unit_price decimal(18, 6),
    total_amount decimal(19, 4),
    currency varchar(10) DEFAULT 'USD',
    status varchar(20) NOT NULL DEFAULT 'DRAFT', -- 'DRAFT', 'SUBMITTED', 'APPROVED', 'SETTLED', 'CANCELLED', 'REJECTED'
    transfer_date date NOT NULL,
    settlement_date date,
    reference_number varchar(50),
    notes text,
    created_by varchar(100) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    submitted_by varchar(100),
    submitted_at timestamptz,
    approved_by varchar(100),
    approved_at timestamptz,
    settled_by varchar(100),
    settled_at timestamptz,
    cancelled_by varchar(100),
    cancelled_at timestamptz,
    cancel_reason text,
    updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX ix_fund_certificate_transfers_type ON trading.fund_certificate_transfers(transfer_type);
CREATE INDEX ix_fund_certificate_transfers_status ON trading.fund_certificate_transfers(status);
CREATE INDEX ix_fund_certificate_transfers_source ON trading.fund_certificate_transfers(source_portfolio_id);
CREATE INDEX ix_fund_certificate_transfers_target ON trading.fund_certificate_transfers(target_portfolio_id);
CREATE INDEX ix_fund_certificate_transfers_dates ON trading.fund_certificate_transfers(transfer_date, settlement_date);
```

### 4. Transfer Status History Table

```sql
CREATE TABLE IF NOT EXISTS trading.fund_certificate_transfer_history (
    history_id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    transfer_id uuid NOT NULL REFERENCES trading.fund_certificate_transfers(transfer_id) ON DELETE CASCADE,
    from_status varchar(20),
    to_status varchar(20) NOT NULL,
    changed_by varchar(100) NOT NULL,
    changed_at timestamptz NOT NULL DEFAULT now(),
    note text,
    metadata jsonb
);

CREATE INDEX ix_fund_certificate_transfer_history_transfer ON trading.fund_certificate_transfer_history(transfer_id);
CREATE INDEX ix_fund_certificate_transfer_history_date ON trading.fund_certificate_transfer_history(changed_at);
```

## Data Models (C#)

### 1. Certificate Type Entity

```csharp
internal sealed class FundCertificateType
{
    public Guid TypeId { get; set; }
    public string FundId { get; set; } = string.Empty;
    public string CertificateCode { get; set; } = string.Empty;
    public string CertificateName { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public decimal UnitNav { get; set; } = 1.0m;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
```

### 2. Certificate Balance Entity

```csharp
internal sealed class FundCertificateBalance
{
    public Guid BalanceId { get; set; }
    public Guid PortfolioId { get; set; }
    public Guid CertificateTypeId { get; set; }
    public decimal Quantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal PendingInQuantity { get; set; }
    public decimal PendingOutQuantity { get; set; }
    public DateOnly? LastValuationDate { get; set; }
    public decimal? LastValuationPrice { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
```

### 3. Certificate Transfer Entity

```csharp
internal sealed class FundCertificateTransfer
{
    public Guid TransferId { get; set; }
    public string TransferType { get; set; } = string.Empty; // "ISSUANCE", "REDEMPTION", "INTERNAL_TRANSFER"
    public Guid CertificateTypeId { get; set; }
    public Guid? SourcePortfolioId { get; set; }
    public Guid? TargetPortfolioId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal? TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "DRAFT";
    public DateOnly TransferDate { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? SettledBy { get; set; }
    public DateTimeOffset? SettledAt { get; set; }
    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
```

## API Design

### 1. Certificate Types Management

```
GET    /api/admin/trading/fund-certificates/types
POST   /api/admin/trading/fund-certificates/types
GET    /api/admin/trading/fund-certificates/types/{typeId}
PUT    /api/admin/trading/fund-certificates/types/{typeId}
DELETE /api/admin/trading/fund-certificates/types/{typeId}
```

### 2. Certificate Balances

```
GET    /api/admin/trading/portfolios/{portfolioId}/certificate-balances
GET    /api/admin/trading/portfolios/{portfolioId}/certificate-balances/{certificateTypeId}
POST   /api/admin/trading/portfolios/{portfolioId}/certificate-balances/{certificateTypeId}/adjust
```

### 3. Certificate Transfers

```
GET    /api/admin/trading/fund-certificates/transfers
POST   /api/admin/trading/fund-certificates/transfers
GET    /api/admin/trading/fund-certificates/transfers/{transferId}
PUT    /api/admin/trading/fund-certificates/transfers/{transferId}
DELETE /api/admin/trading/fund-certificates/transfers/{transferId}

POST   /api/admin/trading/fund-certificates/transfers/{transferId}/submit
POST   /api/admin/trading/fund-certificates/transfers/{transferId}/approve
POST   /api/admin/trading/fund-certificates/transfers/{transferId}/reject
POST   /api/admin/trading/fund-certificates/transfers/{transferId}/settle
POST   /api/admin/trading/fund-certificates/transfers/{transferId}/cancel
GET    /api/admin/trading/fund-certificates/transfers/{transferId}/history
```

## Workflow States

### Transfer Status Flow:

```
ISSUANCE/REDEMPTION:
DRAFT → SUBMITTED → APPROVED → SETTLED
                     ↓
                  REJECTED/CANCELLED

INTERNAL TRANSFER:
DRAFT → SUBMITTED → APPROVED → SETTLED
                     ↓
                  REJECTED/CANCELLED
```

### Status Definitions:

- **DRAFT**: Initial state, transfer can be modified
- **SUBMITTED**: Transfer submitted for approval, cannot be modified
- **APPROVED**: Transfer approved by back office, ready for settlement
- **SETTLED**: Transfer completed, balances updated
- **REJECTED**: Transfer rejected during approval
- **CANCELLED**: Transfer cancelled by creator before settlement

## Business Rules

### 1. Validation Rules

- Quantity must be positive
- For INTERNAL_TRANSFER: both source and target portfolios required
- For ISSUANCE: only target portfolio required
- For REDEMPTION: only source portfolio required
- Transfer date cannot be in the past (except for back-dated corrections)
- Unit price required for ISSUANCE/REDEMPTION with monetary value
- Sufficient available balance in source portfolio for REDEMPTION/INTERNAL_TRANSFER

### 2. Balance Updates

- **DRAFT → SUBMITTED**: Reserve quantities (increase pending_out on source, pending_in on target)
- **SUBMITTED → APPROVED**: No balance changes
- **APPROVED → SETTLED**: Update actual balances (decrease quantity on source, increase on target)
- **CANCELLED/REJECTED**: Release reserved quantities

### 3. Compliance Checks

- Minimum/maximum transfer amounts
- Daily transfer limits per portfolio
- Approval thresholds based on amount
- KYC/AML checks for large transfers

## Integration Points

### 1. Portfolio Service

- Validate portfolio existence and status
- Check portfolio constraints and limits

### 2. Compliance Service

- Pre-transfer compliance validation
- AML/KYC checks for large transfers

### 3. Accounting Service (Future)

- Journal entries for monetary transfers
- NAV calculation impact

### 4. Notification Service

- Status change notifications
- Approval requests for back office

## Implementation Steps

### Week 1: Database & Data Models

1. Create database migration scripts
2. Add entities to TradingDbContext
3. Update DbContext configuration
4. Create DTOs for API contracts
5. Create repository interface

### Week 2: Repository Implementation

1. Implement certificate type repository methods
2. Implement certificate balance repository methods
3. Implement certificate transfer repository methods
4. Add transaction handling for balance updates
5. Implement status transition logic

### Week 3: API Endpoints

1. Create CertificateEndpoints class
2. Implement certificate type endpoints
3. Implement certificate balance endpoints
4. Implement certificate transfer CRUD endpoints
5. Implement transfer workflow endpoints (submit, approve, settle, etc.)

### Week 4: Business Logic & Testing

1. Implement business validation rules
2. Add integration with compliance service
3. Create unit tests for repository
4. Create integration tests for endpoints
5. End-to-end workflow testing

## API Contracts (DTOs)

### 1. Certificate Type DTOs

```csharp
public sealed record CreateCertificateTypeRequest(
    string FundId,
    string CertificateCode,
    string CertificateName,
    string Currency,
    decimal UnitNav);

public sealed record CertificateTypeDto(
    Guid TypeId,
    string FundId,
    string CertificateCode,
    string CertificateName,
    string Currency,
    decimal UnitNav,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
```

### 2. Certificate Balance DTOs

```csharp
public sealed record CertificateBalanceDto(
    Guid BalanceId,
    Guid PortfolioId,
    Guid CertificateTypeId,
    string CertificateCode,
    string CertificateName,
    decimal Quantity,
    decimal AvailableQuantity,
    decimal PendingInQuantity,
    decimal PendingOutQuantity,
    decimal? LastValuationPrice,
    DateOnly? LastValuationDate,
    DateTimeOffset UpdatedAt);

public sealed record AdjustCertificateBalanceRequest(
    decimal QuantityDelta,
    string Reason,
    DateTimeOffset? EffectiveDate);
```

### 3. Certificate Transfer DTOs

```csharp
public sealed record CreateCertificateTransferRequest(
    string TransferType, // "ISSUANCE", "REDEMPTION", "INTERNAL_TRANSFER"
    Guid CertificateTypeId,
    Guid? SourcePortfolioId,
    Guid? TargetPortfolioId,
    decimal Quantity,
    decimal? UnitPrice,
    DateOnly TransferDate,
    string? ReferenceNumber,
    string? Notes);

public sealed record CertificateTransferDto(
    Guid TransferId,
    string TransferType,
    Guid CertificateTypeId,
    string CertificateCode,
    string CertificateName,
    Guid? SourcePortfolioId,
    string? SourcePortfolioName,
    Guid? TargetPortfolioId,
    string? TargetPortfolioName,
    decimal Quantity,
    decimal? UnitPrice,
    decimal? TotalAmount,
    string Currency,
    string Status,
    DateOnly TransferDate,
    DateOnly? SettlementDate,
    string? ReferenceNumber,
    string? Notes,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    string? SubmittedBy,
    DateTimeOffset? SubmittedAt,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    string? SettledBy,
    DateTimeOffset? SettledAt,
    string? CancelledBy,
    DateTimeOffset? CancelledAt,
    string? CancelReason,
    DateTimeOffset UpdatedAt);

public sealed record SubmitTransferRequest(string? Notes);
public sealed record ApproveTransferRequest(string? Notes);
public sealed record RejectTransferRequest(string Reason);
public sealed record SettleTransferRequest(DateOnly SettlementDate, string? Notes);
public sealed record CancelTransferRequest(string Reason);
```

## Configuration

### appsettings.json

```json
{
  "FundCertificate": {
    "DefaultSettlementDays": 2,
    "MaxDraftAgeDays": 7,
    "AutoCancelDrafts": true,
    "ApprovalThreshold": 1000000.0,
    "DailyTransferLimit": 5000000.0,
    "MinTransferAmount": 1000.0,
    "MaxTransferAmount": 10000000.0
  }
}
```

## Testing Strategy

### Unit Tests

- Repository method tests
- Business validation logic tests
- Status transition tests
- Balance calculation tests

### Integration Tests

- API endpoint tests
- Database transaction tests
- Workflow state transition tests
- Concurrent transfer handling tests

### End-to-End Tests

- Complete transfer workflow
- Balance consistency checks
- Error handling and rollback scenarios
- Performance under load

## Migration Strategy

### Phase 1: Schema Deployment

1. Deploy database migrations in non-production
2. Backfill certificate types from existing fund data
3. Initialize balances from existing portfolio holdings

### Phase 2: Feature Flag Deployment

1. Deploy code with feature flags
2. Enable for test portfolios only
3. Gradually roll out to production portfolios

### Phase 3: Full Deployment

1. Enable for all portfolios
2. Migrate existing manual processes
3. Decommission legacy systems

## Monitoring & Observability

### Key Metrics

- Transfer processing latency
- Transfer success/failure rates
- Balance update accuracy
- API response times
- Concurrent transfer counts

### Alerts

- Failed transfer submissions
- Balance inconsistencies
- High latency in settlement
- System errors in compliance checks

### Logging

- All transfer state changes
- Balance update operations
- Compliance check results
- User actions for audit trail

## Success Criteria

### Technical

1. ✅ Database schema deployed and tested
2. ✅ API endpoints functional and documented
3. ✅ Business logic correctly implemented
4. ✅ Integration tests passing
5. ✅ Performance targets met (< 200ms for CRUD operations)

### Business

1. ✅ Internal certificate transfers operational
2. ✅ Balance tracking accurate
3. ✅ Workflow states properly enforced
4. ✅ Audit trail complete
5. ✅ User acceptance testing passed

## Dependencies

### Internal Services

- Portfolio Service: Portfolio validation and constraints
- Compliance Service: Transfer validation and AML checks
- Notification Service: Status change notifications

### External Systems

- PostgreSQL: Database for new tables
- RabbitMQ: Event publishing for transfers
- Redis: Optional caching for balances

## Risk Mitigation

### Technical Risks

1. **Data consistency**: Use database transactions for balance updates
2. **Concurrency issues**: Implement optimistic concurrency control
3. **Performance degradation**: Add indexes and query optimization
4. **Integration failures**: Circuit breakers and fallback mechanisms

### Business Risks

1. **Regulatory compliance**: Regular compliance reviews
2. **Operational errors**: Comprehensive validation and audit trails
3. **User training**: Documentation and training materials
4. **Process changes**: Gradual rollout with user feedback

---

## Next Steps

1. Review and approve this design
2. Create detailed task breakdown
3. Begin database implementation
4. Start development sprints
5. Plan testing and deployment
