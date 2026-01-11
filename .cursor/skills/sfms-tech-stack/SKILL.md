---
name: sfms-tech-stack
description: Tech stack and notice
---

# Investor Management Services - Summary

## Services Created: 8

### Framework Distribution

| Framework | Count | Services |
|-----------|-------|----------|
| ABP Framework | 5 | Identity, InvestorProfile, eKYC, Compliance, Audit |
| Minimal API | 3 | FundBalance, Payment, Notification |

## Service Comparison

| Service | Framework | Primary Purpose | Key Technologies | Communication |
|---------|-----------|-----------------|------------------|---------------|
| **IdentityService** | ABP | Authentication & Authorization | ABP Identity, JWT, 2FA | REST, gRPC |
| **InvestorProfileService** | ABP | Investor Data Management | ABP DDD, EF Core | REST, gRPC, Events |
| **EkycService** | ABP | Identity Verification | ABP, VNeID, OCR | REST, gRPC, Events |
| **ComplianceService** | ABP | AML/PEP Screening | ABP, Background Jobs | gRPC, Events |
| **AuditService** | ABP | Audit Logging | ABP Audit, TimescaleDB | gRPC, Events |
| **FundBalanceService** | Minimal API | Balance & NAV Queries | Dapper, Redis | gRPC, REST |
| **PaymentService** | Minimal API | Payment Processing | Dapper, Saga, Redis | gRPC, REST, Events |
| **NotificationService** | Minimal API | Multi-channel Notifications | Channels, Templates | gRPC, Events |

## API Endpoints Overview

### IdentityService
```
POST   /api/auth/register
POST   /api/auth/login
POST   /api/auth/verify-otp
POST   /api/auth/enable-2fa
```

### InvestorProfileService
```
POST   /api/investors
GET    /api/investors/{id}
PUT    /api/investors/{id}
PATCH  /api/investors/{id}/status
```

### EkycService
```
POST   /api/ekyc/submit
GET    /api/ekyc/status/{investorId}
POST   /api/ekyc/retry
```

### ComplianceService
```
POST   /api/compliance/aml-check
POST   /api/compliance/pep-check
POST   /api/compliance/manual-approve
```

### FundBalanceService
```
GET    /api/funds/balances?investorId={id}
GET    /api/funds/nav/{fundId}
GET    /api/funds/transactions/{investorId}
```

### PaymentService
```
POST   /api/payments/deposit
POST   /api/payments/withdraw
GET    /api/payments/status/{transactionId}
```

### NotificationService
```
POST   /api/notifications/email
POST   /api/notifications/sms
POST   /api/notifications/push
```

### AuditService
```
POST   /api/audit/log
GET    /api/audit/investor/{id}
GET    /api/audit/compliance-report
```

## Database Schema Overview

### Total Databases: 8 (One per service)

| Service | Database Name | Key Tables | Estimated Size |
|---------|---------------|------------|----------------|
| Identity | `sfms_identity` | Users, Roles, Permissions | Small |
| InvestorProfile | `sfms_investor_profile` | Investors, BankAccounts | Medium |
| Ekyc | `sfms_ekyc` | Submissions, Documents, Results | Medium |
| Compliance | `sfms_compliance` | Checks, Blacklist, Reviews | Medium |
| FundBalance | `sfms_fund_balance` | Balances, Transactions, NAV | Large |
| Payment | `sfms_payment` | Transactions, SagaState | Large |
| Notification | `sfms_notification` | Notifications, Templates | Large |
| Audit | `sfms_audit` | AuditLogs, EntityChanges | Very Large |

## Event Flow Map

```
[Registration Flow]
IdentityService --InvestorCreated--> InvestorProfileService
InvestorProfileService --InvestorCreated--> EkycService
EkycService --EkycCompleted--> ComplianceService
ComplianceService --ComplianceApproved--> InvestorProfileService
InvestorProfileService --InvestorActivated--> NotificationService

[Transaction Flow]
PaymentService --PaymentInitiated--> FundBalanceService
PaymentService --PaymentCompleted--> AuditService
PaymentService --PaymentCompleted--> NotificationService

[Audit Flow]
All Services --*Events--> AuditService
```

## Technology Stack Summary

### ABP Services Stack
```
Framework:        ABP Framework 8.x
ORM:             Entity Framework Core
Database:        PostgreSQL
Auth:            ABP Identity + Duende IdentityServer
Event Bus:       ABP Distributed Event Bus + RabbitMQ
Audit:           ABP Audit Logging (built-in)
Background Jobs: ABP Background Jobs
```

### Minimal API Services Stack
```
Framework:       ASP.NET Core 8.0 Minimal API
Data Access:     Dapper (micro-ORM)
Database:        PostgreSQL
Caching:         Redis (StackExchange.Redis)
Event Bus:       MassTransit + RabbitMQ
Saga:           MassTransit Saga
Resilience:     Polly (Retry, Circuit Breaker)
```

### Shared Infrastructure
```
API Gateway:     YARP (Yet Another Reverse Proxy)
Event Bus:       RabbitMQ
Cache:          Redis
Database:       PostgreSQL
Observability:  OpenTelemetry
Container:      Docker
Orchestration:  Kubernetes + .NET Aspire
```

## Performance Characteristics

| Service | Expected Load | Performance Strategy |
|---------|---------------|---------------------|
| IdentityService | Medium | Session caching, JWT |
| InvestorProfileService | Medium | Standard EF Core |
| EkycService | Low | Async processing |
| ComplianceService | Low | Background jobs |
| FundBalanceService | **Very High** | Dapper, Redis cache, read replicas |
| PaymentService | High | Saga, idempotency, async |
| NotificationService | **Very High** | Channels, batch processing |
| AuditService | High | Async logging, partitioning |

## Security Requirements

| Service | Security Level | Special Requirements |
|---------|----------------|---------------------|
| IdentityService | **Critical** | Password hashing, 2FA, rate limiting |
| InvestorProfileService | High | PII encryption, GDPR compliance |
| EkycService | **Critical** | Document encryption, secure storage |
| ComplianceService | **Critical** | Immutable logs, regulatory compliance |
| FundBalanceService | High | Authorization checks |
| PaymentService | **Critical** | PCI DSS, encryption, idempotency |
| NotificationService | Medium | Unsubscribe, rate limiting |
| AuditService | **Critical** | Immutable, tamper-proof |

## Scalability Strategy

### Horizontal Scaling
- **All services are stateless** - can scale horizontally
- Load balancing via Kubernetes
- Database connection pooling

### Vertical Scaling
- **FundBalanceService**: Most CPU-intensive (NAV calculations)
- **AuditService**: Most storage-intensive (long-term retention)
- **NotificationService**: High I/O (external API calls)

### Caching Strategy
| Service | Cache Type | TTL | Purpose |
|---------|-----------|-----|---------|
| FundBalanceService | Redis | 15 min | NAV data |
| PaymentService | Redis | 24 hr | Idempotency keys |
| NotificationService | Redis | 1 min | Rate limiting |

## Inter-Service Dependencies

```
IdentityService (Core - no dependencies)
    ↓
InvestorProfileService
    ↓ ↓
    ↓ EkycService → ComplianceService
    ↓
FundBalanceService ← PaymentService
    ↓                    ↓
    NotificationService (consumes all events)
              ↓
    AuditService (logs everything)
```

## Development Priorities

### Phase 1: Foundation (Week 1-2)
1. IdentityService - Authentication/Authorization
2. InvestorProfileService - Core domain
3. AuditService - Enable logging

### Phase 2: Verification (Week 3-4)
4. EkycService - Identity verification
5. ComplianceService - Risk management

### Phase 3: Transactions (Week 5-6)
6. FundBalanceService - Balance tracking
7. PaymentService - Payment processing

### Phase 4: Communication (Week 7)
8. NotificationService - User communication

## Files Created

```
services/
├── README.md                      ✓ Service overview
├── ARCHITECTURE.md                ✓ Detailed architecture
├── QUICKSTART.md                  ✓ Development guide
├── SERVICE_SUMMARY.md             ✓ This file
├── IdentityService/README.md      ✓ Service details
├── InvestorProfileService/README.md ✓ Service details
├── EkycService/README.md          ✓ Service details
├── ComplianceService/README.md    ✓ Service details
├── FundBalanceService/README.md   ✓ Service details
├── PaymentService/README.md       ✓ Service details
├── NotificationService/README.md  ✓ Service details
└── AuditService/README.md         ✓ Service details
```

## Next Implementation Steps

1. **Initialize Projects**
   - Use ABP CLI for ABP services
   - Create Minimal API projects
   - Set up solution structure

2. **Setup Infrastructure**
   - Docker Compose for local dev
   - PostgreSQL databases
   - RabbitMQ message broker
   - Redis cache

3. **Define Contracts**
   - gRPC proto files
   - Event message contracts
   - API contracts (OpenAPI)

4. **Implement Core Logic**
   - Domain models
   - Business logic
   - Data access layer

5. **Add Cross-Cutting Concerns**
   - Authentication/Authorization
   - Logging
   - Error handling
   - Health checks

6. **Testing**
   - Unit tests
   - Integration tests
   - Contract tests
   - E2E tests

7. **DevOps**
   - CI/CD pipelines
   - Docker images
   - Kubernetes manifests
   - Monitoring setup

## Compliance & Regulations

All services must adhere to:
- **GDPR**: Personal data protection
- **PCI DSS**: Payment card data security (PaymentService)
- **KYC/AML**: Know Your Customer regulations (EkycService, ComplianceService)
- **Financial regulations**: Local fund management regulations
- **Data retention**: 7-10 years for audit logs

## Success Metrics

### Performance
- API response time < 200ms (95th percentile)
- NAV calculation < 1 second
- Payment processing < 3 seconds

### Availability
- 99.9% uptime for critical services
- 99.5% uptime for non-critical services

### Scalability
- Handle 10,000 concurrent users
- Process 1,000 transactions/minute
- Store 10M+ audit records

## Status

🚧 **Setup Phase Complete**

All service directories and documentation have been created. Ready for implementation!
