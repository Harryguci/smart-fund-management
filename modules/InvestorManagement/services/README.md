# Investor Management Services

## Overview
This directory contains all microservices for the Investor Management Module in the Smart Fund Management System (SFMS).

## Service Architecture
We follow a **Hybrid Architecture** approach:
- **ABP Framework** for business logic with governance requirements
- **ASP.NET Core Minimal API** for high-performance operations

## Services

### ABP Framework Services

1. **[IdentityService](./IdentityService/)**
   - Authentication & Authorization
   - User management, JWT, 2FA

2. **[InvestorProfileService](./InvestorProfileService/)**
   - Investor profile & bank account management
   - Multi-tenancy support

3. **[EkycService](./EkycService/)**
   - eKYC verification & document processing
   - Integration with VNeID, OCR, face matching

4. **[ComplianceService](./ComplianceService/)**
   - AML/PEP screening
   - Compliance checks & manual approvals

5. **[AuditService](./AuditService/)**
   - Audit logging & compliance trails
   - Security event tracking

### Minimal API Services

6. **[FundBalanceService](./FundBalanceService/)**
   - High-performance balance queries
   - NAV calculations & portfolio valuation

7. **[PaymentService](./PaymentService/)**
   - Payment processing with Saga pattern
   - Bank integration & idempotent operations

8. **[NotificationService](./NotificationService/)**
   - Multi-channel notifications (Email, SMS, Push)
   - Event-driven delivery

## Documentation
- [Architecture Overview](./ARCHITECTURE.md) - Detailed architecture documentation
- [Tech Stack](../docs/technical/tech_stack.md) - Technology decisions
- [Microservices Mapping](../docs/technical/QLNDT - microservices.txt) - Service design

## Status
🚧 **Setup Phase** - Services created, features not yet implemented
