# Investor Management Services - Documentation Index

## Quick Navigation

### Getting Started
1. **[README.md](./README.md)** - Start here for a quick overview
2. **[QUICKSTART.md](./QUICKSTART.md)** - Development setup guide
3. **[ARCHITECTURE.md](./ARCHITECTURE.md)** - Detailed architecture documentation

### Planning & Design
4. **[SERVICE_SUMMARY.md](./SERVICE_SUMMARY.md)** - Complete service comparison and summary
5. **[DIAGRAMS.md](./DIAGRAMS.md)** - Visual architecture diagrams and flows

### Service Documentation

#### ABP Framework Services
6. **[IdentityService/README.md](./IdentityService/README.md)** - Authentication & Authorization
7. **[InvestorProfileService/README.md](./InvestorProfileService/README.md)** - Investor Profile Management
8. **[EkycService/README.md](./EkycService/README.md)** - eKYC Verification
9. **[ComplianceService/README.md](./ComplianceService/README.md)** - Compliance & AML
10. **[AuditService/README.md](./AuditService/README.md)** - Audit & Logging

#### Minimal API Services
11. **[FundBalanceService/README.md](./FundBalanceService/README.md)** - Fund Balance & NAV
12. **[PaymentService/README.md](./PaymentService/README.md)** - Payment Processing
13. **[NotificationService/README.md](./NotificationService/README.md)** - Notifications

## Documentation Map

```
services/
│
├── INDEX.md (This file)          📍 You are here
│
├── README.md                      📖 Overview & Service List
├── ARCHITECTURE.md                🏗️ Detailed Architecture
├── QUICKSTART.md                  🚀 Setup & Development Guide
├── SERVICE_SUMMARY.md             📊 Complete Summary
├── DIAGRAMS.md                    📐 Visual Diagrams
│
├── IdentityService/               🔐 ABP Service
│   └── README.md                  Authentication & Authorization
│
├── InvestorProfileService/        👤 ABP Service
│   └── README.md                  Investor Profile Management
│
├── EkycService/                   ✅ ABP Service
│   └── README.md                  eKYC Verification
│
├── ComplianceService/             ⚖️ ABP Service
│   └── README.md                  Compliance & AML Checks
│
├── AuditService/                  📝 ABP Service
│   └── README.md                  Audit Logging
│
├── FundBalanceService/            💰 Minimal API
│   └── README.md                  Fund Balance & NAV
│
├── PaymentService/                💳 Minimal API
│   └── README.md                  Payment Processing
│
└── NotificationService/           📧 Minimal API
    └── README.md                  Multi-channel Notifications
```

## Reading Paths

### For New Developers
1. Start with [README.md](./README.md) to understand what services exist
2. Read [ARCHITECTURE.md](./ARCHITECTURE.md) to understand the overall design
3. Follow [QUICKSTART.md](./QUICKSTART.md) to set up your development environment
4. Dive into specific service READMEs as needed

### For Architects & Tech Leads
1. Review [ARCHITECTURE.md](./ARCHITECTURE.md) for technical decisions
2. Study [SERVICE_SUMMARY.md](./SERVICE_SUMMARY.md) for service comparison
3. Examine [DIAGRAMS.md](./DIAGRAMS.md) for visual representations
4. Review individual service documentation for detailed specifications

### For Project Managers
1. Start with [README.md](./README.md) for high-level overview
2. Check [SERVICE_SUMMARY.md](./SERVICE_SUMMARY.md) for development priorities
3. Use [DIAGRAMS.md](./DIAGRAMS.md) for stakeholder presentations

### For DevOps Engineers
1. Read [QUICKSTART.md](./QUICKSTART.md) for infrastructure requirements
2. Study [ARCHITECTURE.md](./ARCHITECTURE.md) deployment section
3. Review [DIAGRAMS.md](./DIAGRAMS.md) for deployment topology
4. Check individual service READMEs for specific infrastructure needs

## Key Concepts by Document

### README.md
- Service list and categorization
- Technology stack choices (ABP vs Minimal API)
- Current status

### ARCHITECTURE.md
- Service inventory and rationale
- Communication patterns (REST, gRPC, Events)
- Database strategy (Database per service)
- Key workflows (Registration, Transactions)
- Security architecture
- Scalability strategy
- Deployment architecture

### QUICKSTART.md
- Prerequisites and tools
- Infrastructure setup (Docker Compose)
- Project initialization commands
- Database setup
- gRPC contract definitions
- Development workflow
- Common patterns and examples

### SERVICE_SUMMARY.md
- Service comparison table
- API endpoint overview
- Database schema overview
- Event flow mapping
- Technology stack details
- Performance characteristics
- Security requirements
- Development priorities

### DIAGRAMS.md
- Service architecture diagram
- Sequence diagrams (Registration, Payment)
- Data flow diagrams
- Event-driven architecture
- Database relationships
- Deployment architecture
- Monitoring setup
- Security layers
- CI/CD pipeline

### Individual Service READMEs
Each service README contains:
- Service overview and purpose
- Technology stack
- Key features
- API endpoints
- Database schema
- Events published/subscribed
- Dependencies
- Integration points
- Performance considerations
- Status

## Technology Reference

### ABP Framework Services
**Use for**: Business logic, Governance, Compliance, User-centric features

**Key characteristics**:
- Built-in audit logging
- Multi-tenancy support
- Permission management
- DDD support
- CRUD-heavy operations

**Services**: Identity, InvestorProfile, eKYC, Compliance, Audit

### Minimal API Services
**Use for**: High-performance, Compute-intensive, Stateless operations

**Key characteristics**:
- Low latency
- High throughput
- Dapper for performance
- gRPC-first
- Event-driven

**Services**: FundBalance, Payment, Notification

## External References

### Tech Stack Documentation
- [tech_stack.md](../docs/technical/tech_stack.md) - Technology decisions and guidelines

### Business Documentation
- [project_overview.txt](../docs/technical/project_overview.txt) - SFMS project overview
- [QLNDT - DFD.txt](../docs/technical/QLNDT - DFD.txt) - Data Flow Diagrams
- [QLNDT- BFD.txt](../docs/technical/QLNDT- BFD.txt) - Business Flow Diagrams
- [QLNDT - microservices.txt](../docs/technical/QLNDT - microservices.txt) - Microservices mapping

## Service Dependencies

### No Dependencies
- **IdentityService** - Core authentication service

### Depends on Identity
- **InvestorProfileService** - Needs user authentication
- **AuditService** - Logs user actions

### Depends on InvestorProfile
- **EkycService** - Verifies investor identity
- **FundBalanceService** - Tracks investor balances
- **PaymentService** - Processes investor payments

### Depends on eKYC
- **ComplianceService** - Uses eKYC results for AML checks

### Consumes All Events
- **NotificationService** - Sends notifications based on events
- **AuditService** - Logs all activities

## Common Tasks

### Find Service Information
- Service purpose and features → Individual service README
- API endpoints → Individual service README or SERVICE_SUMMARY
- Database schema → Individual service README

### Understand Workflows
- High-level flows → ARCHITECTURE.md
- Detailed sequences → DIAGRAMS.md
- Business processes → BFD documentation

### Setup Development Environment
- Prerequisites → QUICKSTART.md
- Infrastructure → QUICKSTART.md + ARCHITECTURE.md
- Project initialization → QUICKSTART.md

### Architecture Decisions
- Framework choices → tech_stack.md
- Service boundaries → ARCHITECTURE.md + SERVICE_SUMMARY.md
- Communication patterns → ARCHITECTURE.md

## Status

✅ **Documentation Complete** - All 13 documentation files created

🚧 **Implementation Phase** - Ready to begin service development

## Next Steps

1. **Review Documentation** - Read through all documents
2. **Set Up Infrastructure** - Follow QUICKSTART.md
3. **Initialize Projects** - Create actual service projects
4. **Begin Implementation** - Start with IdentityService

## Document Versions

| Document | Created | Status |
|----------|---------|--------|
| INDEX.md | 2026-01-11 | ✅ Complete |
| README.md | 2026-01-11 | ✅ Complete |
| ARCHITECTURE.md | 2026-01-11 | ✅ Complete |
| QUICKSTART.md | 2026-01-11 | ✅ Complete |
| SERVICE_SUMMARY.md | 2026-01-11 | ✅ Complete |
| DIAGRAMS.md | 2026-01-11 | ✅ Complete |
| IdentityService/README.md | 2026-01-11 | ✅ Complete |
| InvestorProfileService/README.md | 2026-01-11 | ✅ Complete |
| EkycService/README.md | 2026-01-11 | ✅ Complete |
| ComplianceService/README.md | 2026-01-11 | ✅ Complete |
| AuditService/README.md | 2026-01-11 | ✅ Complete |
| FundBalanceService/README.md | 2026-01-11 | ✅ Complete |
| PaymentService/README.md | 2026-01-11 | ✅ Complete |
| NotificationService/README.md | 2026-01-11 | ✅ Complete |

---

**Total Documentation Files**: 14 (including this index)
**Last Updated**: 2026-01-11
**Maintained By**: SFMS Development Team
