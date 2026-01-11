# Compliance & AML Service

## Overview
This service handles compliance checks, Anti-Money Laundering (AML) verification, Politically Exposed Person (PEP) screening, and regulatory compliance using ABP Framework.

## Technology Stack
- **Framework**: ABP Framework
- **Database**: PostgreSQL
- **Communication**: gRPC + REST API (Async operations)
- **Event Bus**: RabbitMQ
- **Workflow**: Background Jobs

## Key Features
- AML (Anti-Money Laundering) screening
- PEP (Politically Exposed Person) check
- Sanctions list screening
- Blacklist management
- Manual approval workflow
- Risk scoring
- Compliance audit trail

## API Endpoints
```
POST /api/compliance/aml-check
POST /api/compliance/pep-check
POST /api/compliance/sanctions-check
POST /api/compliance/manual-approve
POST /api/compliance/manual-reject
GET  /api/compliance/status/{investorId}
GET  /api/compliance/risk-score/{investorId}
POST /api/compliance/blacklist
GET  /api/compliance/blacklist
```

## Database Tables
- ComplianceChecks
  - CheckId (PK)
  - InvestorId (FK)
  - CheckType (AML, PEP, Sanctions)
  - Status (Pending, Passed, Failed, ManualReview)
  - RiskScore
  - CheckedAt
  - ApprovedBy
  - ApprovedAt

- BlacklistEntries
  - EntryId (PK)
  - IdentityNumber
  - FullName
  - Reason
  - AddedBy
  - AddedAt
  - ExpiresAt

- ComplianceRules
  - RuleId (PK)
  - RuleName
  - RuleType
  - Configuration (JSON)
  - IsActive

- ManualReviews
  - ReviewId (PK)
  - CheckId (FK)
  - ReviewerUserId
  - Decision (Approve, Reject)
  - Notes
  - ReviewedAt

## Events Published
- AmlCheckCompleted
- PepCheckCompleted
- ComplianceApproved
- ComplianceRejected
- HighRiskDetected

## Events Subscribed
- EkycCompleted
- InvestorStatusChanged

## Dependencies
- Volo.Abp.Domain
- Volo.Abp.EntityFrameworkCore
- Volo.Abp.EventBus.RabbitMQ
- Volo.Abp.BackgroundJobs
- Volo.Abp.Authorization

## External Integrations
- AML screening service APIs
- PEP database providers
- Sanctions list APIs (OFAC, UN, EU)

## Compliance Features
- Mandatory audit logging for all operations
- Role-based access for manual approvals
- Time-based retention policies
- Regulatory reporting support

## Status
🚧 Setup phase - Not implemented yet
