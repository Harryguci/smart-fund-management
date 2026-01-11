# Investor Profile Service

## Overview
This service manages investor personal information, profile data, and bank account details using ABP Framework.

## Technology Stack
- **Framework**: ABP Framework
- **Database**: PostgreSQL
- **Communication**: gRPC + REST API
- **Event Bus**: RabbitMQ

## Key Features
- Investor profile management (Create, Read, Update)
- Personal information storage
- Bank account management
- Profile status management
- Multi-tenancy support
- Audit logging

## API Endpoints
```
POST   /api/investors
GET    /api/investors/{id}
PUT    /api/investors/{id}
PATCH  /api/investors/{id}/status
GET    /api/investors/{id}/bank-accounts
POST   /api/investors/{id}/bank-accounts
```

## Database Tables
- Investors
  - InvestorId (PK)
  - UserId (FK to Identity)
  - FullName
  - DateOfBirth
  - IdentityNumber
  - Email
  - Phone
  - Address
  - Status
  - CreatedAt
  - UpdatedAt

- BankAccounts
  - BankAccountId (PK)
  - InvestorId (FK)
  - BankName
  - AccountNumber
  - AccountHolderName
  - IsDefault
  - Status

## Events Published
- InvestorCreated
- InvestorUpdated
- InvestorStatusChanged
- BankAccountAdded

## Dependencies
- Volo.Abp.Domain
- Volo.Abp.EntityFrameworkCore
- Volo.Abp.EventBus.RabbitMQ

## Status
🚧 Setup phase - Not implemented yet
