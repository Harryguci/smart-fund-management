# Investor Management Module - Service Architecture

## Overview

The Investor Management Module is designed using a hybrid microservices architecture, following the guidance from the tech stack document. Services are split between ABP Framework (for business logic with governance requirements) and ASP.NET Core Minimal API (for high-performance operations).

## Service Inventory

### ABP Framework Services (Business & Governance)

These services handle user-facing operations with strong requirements for audit, compliance, and workflow management.

1. **Identity & Access Service**

   - Authentication and authorization
   - User management
   - JWT token handling
   - 2FA support

2. **Investor Profile Service**

   - Investor data management
   - Bank account management
   - Profile lifecycle
   - Multi-tenancy support

3. **eKYC Service**

   - Document verification
   - OCR and face matching
   - Integration with VNeID
   - Manual review workflow

4. **Compliance & AML Service**

   - AML screening
   - PEP checks
   - Sanctions screening
   - Manual approval workflows

5. **Audit & Logging Service**
   - Comprehensive audit trails
   - Compliance reporting
   - Security event logging
   - Data retention

### Minimal API Services (High Performance)

These services handle compute-intensive and high-throughput operations with low latency requirements.

6. **Fund Balance Service**

   - Real-time balance queries
   - NAV calculations
   - Transaction history
   - Portfolio valuation

7. **Payment Integration Service**

   - Deposit/withdrawal processing
   - Bank integration
   - Saga orchestration
   - Idempotent operations

8. **Notification Service**
   - Multi-channel notifications
   - Batch sending
   - Event-driven delivery
   - Template management

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                          API Gateway (YARP)                          │
│                      Authentication & Routing                         │
└─────────────────────────────────────────────────────────────────────┘
                                    │
        ┌───────────────────────────┼───────────────────────────┐
        │                           │                           │
        ▼                           ▼                           ▼
┌───────────────┐          ┌───────────────┐          ┌───────────────┐
│   Identity    │          │   Investor    │          │     eKYC      │
│    Service    │◄────────►│    Profile    │◄────────►│    Service    │
│  (ABP)        │          │   Service     │          │    (ABP)      │
└───────────────┘          │    (ABP)      │          └───────────────┘
                           └───────────────┘
        │                           │                           │
        │                           │                           │
        ▼                           ▼                           ▼
┌───────────────┐          ┌───────────────┐          ┌───────────────┐
│  Compliance   │          │ Fund Balance  │          │   Payment     │
│  & AML Svc    │◄────────►│   Service     │◄────────►│ Integration   │
│    (ABP)      │          │ (Minimal API) │          │    Service    │
└───────────────┘          └───────────────┘          │ (Minimal API) │
                                                       └───────────────┘
        │                           │                           │
        │                           │                           │
        ▼                           ▼                           ▼
┌───────────────┐          ┌───────────────┐          ┌───────────────┐
│ Notification  │          │     Audit     │          │   Event Bus   │
│    Service    │◄─────────┤   Service     │◄─────────┤   (RabbitMQ)  │
│ (Minimal API) │          │    (ABP)      │          │               │
└───────────────┘          └───────────────┘          └───────────────┘
                                    │
                                    ▼
                           ┌───────────────┐
                           │  PostgreSQL   │
                           │   Databases   │
                           │ (per service) │
                           └───────────────┘
```

## Communication Patterns

### Synchronous Communication

- **REST API**: External clients → API Gateway → Services
- **gRPC**: Internal service-to-service communication

### Asynchronous Communication

- **RabbitMQ**: Event-driven communication
- **Domain Events**: Cross-service notifications

## Data Management

### Database per Service

Each service maintains its own PostgreSQL database:

- `sfms_identity`
- `sfms_investor_profile`
- `sfms_ekyc`
- `sfms_compliance`
- `sfms_fund_balance`
- `sfms_payment`
- `sfms_notification`
- `sfms_audit`

### Shared Data Access

- No direct database access between services
- All data sharing via APIs or events
- CQRS pattern for read/write separation

## Key Workflows

### 1. Investor Registration & Activation

```
Investor → Identity Service (Register)
         ↓
Investor Profile Service (Create Profile)
         ↓
eKYC Service (Verify Identity)
         ↓
Compliance Service (AML/PEP Check)
         ↓
Investor Profile Service (Activate Account)
         ↓
Notification Service (Welcome Email)
```

### 2. Fund Transaction Flow

```
Investor → Payment Service (Initiate Deposit)
         ↓
Payment Service → Bank Integration (Transfer)
         ↓
Fund Balance Service (Update Balance)
         ↓
Audit Service (Log Transaction)
         ↓
Notification Service (Confirmation)
```

### 3. Compliance Check Flow

```
Event (New Investor/Transaction) → Compliance Service
                                    ↓
                            AML/PEP Screening
                                    ↓
                            Risk Scoring
                                    ↓
                        Manual Review (if needed)
                                    ↓
                            Audit Service (Log)
```

## Technology Stack Summary

### ABP Services

- ABP Framework 10.x
- Entity Framework Core
- PostgreSQL
- Built-in features:
  - Audit Logging
  - Multi-tenancy
  - Permission Management
  - Domain-Driven Design support

### Minimal API Services

- ASP.NET Core 10.0
- Dapper (micro-ORM)
- PostgreSQL
- Redis (caching)
- gRPC
- Performance-optimized

### Cross-Cutting

- **API Gateway**: YARP
- **Event Bus**: RabbitMQ + MassTransit
- **Caching**: Redis
- **Observability**: OpenTelemetry
- **Container Orchestration**: Kubernetes + .NET Aspire

## Security

### Authentication & Authorization

- JWT tokens issued by Identity Service
- Role-based access control (RBAC)
- Permission-based authorization
- API Gateway validates all requests

### Data Protection

- Encryption at rest
- TLS for all communications
- Sensitive data masking in logs
- GDPR compliance

## Scalability Strategy

### Horizontal Scaling

- All services are stateless
- Load balancing via Kubernetes
- Database connection pooling

### Caching Strategy

- Redis for NAV data (Fund Balance)
- Redis for rate limiting (Notification, Payment)
- Redis for idempotency keys (Payment)

### Performance Optimization

- Dapper for high-performance queries
- gRPC for inter-service communication
- Async/await patterns throughout
- Background jobs for long-running operations

## Deployment

### Container Strategy

Each service runs in its own container:

```
sfms/identity-service:latest
sfms/investor-profile-service:latest
sfms/ekyc-service:latest
sfms/compliance-service:latest
sfms/fund-balance-service:latest
sfms/payment-service:latest
sfms/notification-service:latest
sfms/audit-service:latest
```

### Environment Configuration

- Development
- Staging
- Production

### Health Checks

All services expose:

- `/health` - Basic health check
- `/health/ready` - Readiness probe
- `/health/live` - Liveness probe

## Monitoring & Observability

### Metrics

- Request/response times
- Error rates
- Resource utilization

### Tracing

- Distributed tracing with OpenTelemetry
- Correlation IDs across services

### Logging

- Structured logging (JSON)
- Centralized log aggregation
- Log levels: Debug, Info, Warning, Error, Critical

## Development Guidelines

### Service Independence

- Each service can be developed independently
- Separate Git repositories or mono-repo structure
- Independent deployment pipelines

### API Contracts

- gRPC proto files for internal APIs
- OpenAPI/Swagger for REST APIs
- Versioning strategy (v1, v2)

### Testing Strategy

- Unit tests (business logic)
- Integration tests (database, external APIs)
- Contract tests (service interactions)
- End-to-end tests (critical workflows)

## Next Steps

1. Initialize project structure for each service
2. Set up CI/CD pipelines
3. Implement database schemas
4. Define gRPC contracts
5. Implement core business logic
6. Add observability
7. Performance testing
8. Security hardening
9. Documentation

## References

- [Tech Stack Documentation](../docs/technical/tech_stack.md)
- [BFD Documentation](../docs/technical/QLNDT- BFD.txt)
- [Microservices Mapping](../docs/technical/QLNDT - microservices.txt)
