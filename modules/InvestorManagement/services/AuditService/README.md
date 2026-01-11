# Audit & Logging Service

## Overview
This service provides comprehensive audit logging, compliance tracking, and activity monitoring for all investor-related operations using ABP Framework's built-in audit capabilities.

## Technology Stack
- **Framework**: ABP Framework
- **Database**: PostgreSQL (separate audit database)
- **Communication**: gRPC + REST API
- **Event Bus**: RabbitMQ
- **Time-series**: Optional TimescaleDB extension for PostgreSQL

## Key Features
- Automatic audit logging via ABP interceptors
- User activity tracking
- Compliance audit trail
- Data change tracking (before/after values)
- Security event logging
- Query and reporting APIs
- Data retention policies
- GDPR compliance support

## API Endpoints
```
POST /api/audit/log
GET  /api/audit/investor/{id}
GET  /api/audit/user/{userId}
GET  /api/audit/search
GET  /api/audit/compliance-report
GET  /api/audit/activity-report
GET  /api/audit/security-events
POST /api/audit/export
```

## Database Tables
- AuditLogs
  - LogId (PK)
  - TenantId
  - UserId
  - InvestorId
  - ServiceName
  - MethodName
  - Parameters (JSON)
  - ExecutionTime (ms)
  - ClientIpAddress
  - BrowserInfo
  - HttpMethod
  - Url
  - HttpStatusCode
  - Timestamp

- EntityChanges
  - ChangeId (PK)
  - LogId (FK)
  - EntityTypeFullName
  - EntityId
  - ChangeType (Created, Updated, Deleted)
  - ChangeTime

- EntityPropertyChanges
  - PropertyChangeId (PK)
  - ChangeId (FK)
  - PropertyName
  - PropertyTypeFullName
  - OriginalValue
  - NewValue

- SecurityEvents
  - EventId (PK)
  - UserId
  - EventType (Login, Logout, FailedLogin, PasswordChange, 2FAEnabled)
  - IpAddress
  - Timestamp
  - Success
  - FailureReason

- ComplianceAuditTrail
  - TrailId (PK)
  - InvestorId (FK)
  - CheckType (eKYC, AML, PEP)
  - Action
  - PerformedBy
  - Result
  - Timestamp
  - Metadata (JSON)

## Audit Categories

### User Actions
- Registration
- Login/Logout
- Profile updates
- Password changes
- 2FA operations

### eKYC Operations
- Document submissions
- Verification attempts
- Manual reviews
- Status changes

### Compliance Operations
- AML checks
- PEP screenings
- Manual approvals/rejections
- Risk assessments

### Financial Operations
- Deposits
- Withdrawals
- Balance queries
- Transaction history access

### Administrative Actions
- Account status changes
- Permission changes
- Configuration updates

## Events Subscribed
- All domain events from other services
- Security events
- Configuration changes

## Compliance Features
- Immutable audit logs (append-only)
- Tamper detection
- Cryptographic signatures (optional)
- Long-term retention (7-10 years)
- GDPR right to access
- Audit export for regulators

## Performance Optimizations
- Async logging to avoid blocking
- Batch inserts
- Separate database for audit logs
- Partitioning by date
- Archive old logs to cold storage

## Query Capabilities
- Full-text search
- Time-range queries
- User activity timeline
- Compliance reports
- Security incident investigation
- Data lineage tracking

## Retention Policies
- Active logs: 1 year (hot storage)
- Archived logs: 7 years (cold storage)
- Compliance logs: 10 years (regulatory requirement)

## Dependencies
- Volo.Abp.Auditing
- Volo.Abp.EntityFrameworkCore
- Volo.Abp.EventBus.RabbitMQ
- Volo.Abp.BackgroundJobs

## Security
- Role-based access to audit logs
- Audit log viewing requires special permission
- Audit logs cannot be modified or deleted
- Encrypted sensitive data in logs

## Reporting
- Daily activity reports
- Compliance audit reports
- Security incident reports
- User behavior analytics

## Status
🚧 Setup phase - Not implemented yet
