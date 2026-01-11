# Investor Management Services - Visual Diagrams

## 1. Service Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                      Client Applications                         │
│          (Web Dashboard, Mobile App, Admin Panel)                │
└──────────────────────────┬──────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────────┐
│                    API Gateway (YARP)                            │
│        • Authentication                                          │
│        • Rate Limiting                                           │
│        • Request Routing                                         │
└──────────────────────────┬──────────────────────────────────────┘
                           │
        ┌──────────────────┼──────────────────┐
        │                  │                  │
        ▼                  ▼                  ▼
┌──────────────┐  ┌──────────────┐  ┌──────────────┐
│   Identity   │  │   Investor   │  │     eKYC     │
│   Service    │  │   Profile    │  │   Service    │
│   (ABP)      │  │   Service    │  │    (ABP)     │
│              │  │    (ABP)     │  │              │
│ Port: 5001   │  │ Port: 5002   │  │ Port: 5003   │
└──────┬───────┘  └──────┬───────┘  └──────┬───────┘
       │                 │                  │
       └────────┬────────┴────────┬─────────┘
                │                 │
        ┌───────┴────────┐  ┌────┴──────────┐
        ▼                ▼  ▼               ▼
┌──────────────┐  ┌──────────────┐  ┌──────────────┐
│ Compliance   │  │ Fund Balance │  │   Payment    │
│ & AML Svc    │  │   Service    │  │ Integration  │
│   (ABP)      │  │ (Minimal API)│  │   Service    │
│              │  │              │  │(Minimal API) │
│ Port: 5004   │  │ Port: 5005   │  │ Port: 5006   │
└──────┬───────┘  └──────┬───────┘  └──────┬───────┘
       │                 │                  │
       └────────┬────────┴────────┬─────────┘
                │                 │
        ┌───────┴────────┐  ┌────┴──────────┐
        ▼                ▼  ▼               ▼
┌──────────────┐  ┌──────────────┐  ┌──────────────┐
│Notification  │  │    Audit     │  │   RabbitMQ   │
│   Service    │  │   Service    │  │  Event Bus   │
│(Minimal API) │  │    (ABP)     │  │              │
│              │  │              │  │              │
│ Port: 5007   │  │ Port: 5008   │  │ Port: 5672   │
└──────────────┘  └──────────────┘  └──────────────┘
       │                 │
       └────────┬────────┘
                ▼
     ┌────────────────────┐
     │    PostgreSQL      │
     │   (8 Databases)    │
     │                    │
     │   + Redis Cache    │
     └────────────────────┘
```

## 2. Investor Registration Flow

```mermaid
sequenceDiagram
    participant U as User
    participant I as IdentityService
    participant IP as InvestorProfileService
    participant E as EkycService
    participant C as ComplianceService
    participant N as NotificationService
    participant A as AuditService

    U->>I: POST /auth/register
    I->>I: Create user account
    I->>A: Log registration event
    I->>IP: Publish UserCreated event
    I-->>U: Return user credentials

    IP->>IP: Create investor profile
    IP->>A: Log profile creation
    IP->>E: Publish InvestorCreated event

    U->>E: POST /ekyc/submit (documents)
    E->>E: OCR & Face matching
    E->>A: Log eKYC attempt

    alt eKYC Success
        E->>C: Publish EkycCompleted event
        C->>C: Run AML/PEP checks
        C->>A: Log compliance checks

        alt Compliance Pass
            C->>IP: Publish ComplianceApproved event
            IP->>IP: Activate account
            IP->>N: Publish InvestorActivated event
            N->>U: Send welcome email
            N-->>U: Send SMS confirmation
        else Compliance Fail
            C->>N: Publish ComplianceRejected event
            N->>U: Send rejection notice
        end
    else eKYC Fail
        E->>N: Publish EkycFailed event
        N->>U: Request resubmission
    end
```

## 3. Payment & Transaction Flow

```mermaid
sequenceDiagram
    participant U as User
    participant P as PaymentService
    participant B as BankAPI
    participant F as FundBalanceService
    participant N as NotificationService
    participant A as AuditService

    U->>P: POST /payments/deposit
    P->>P: Create transaction (Pending)
    P->>A: Log transaction initiated

    Note over P: Saga Start

    P->>B: Initiate bank transfer
    B-->>P: Transfer confirmed

    P->>F: gRPC: UpdateBalance
    F->>F: Update certificate balance
    F-->>P: Balance updated

    P->>P: Update transaction (Completed)

    Note over P: Saga Complete

    P->>A: Log transaction completed
    P->>N: Publish PaymentCompleted event

    par Parallel notifications
        N->>U: Email receipt
        N->>U: SMS confirmation
        N->>U: Push notification
    end
```

## 4. Data Flow Diagram

```
┌─────────────┐
│   User      │
│  Actions    │
└──────┬──────┘
       │
       ▼
┌─────────────────────────────────────┐
│    API Gateway Layer                │
│  • Authentication via JWT           │
│  • Request validation               │
│  • Rate limiting                    │
└──────┬──────────────────────────────┘
       │
       ├──────────────┬─────────────┬─────────────┐
       ▼              ▼             ▼             ▼
┌──────────┐   ┌──────────┐  ┌──────────┐  ┌──────────┐
│Identity  │   │Investor  │  │  eKYC    │  │Compliance│
│Service   │   │Profile   │  │ Service  │  │ Service  │
└────┬─────┘   └────┬─────┘  └────┬─────┘  └────┬─────┘
     │              │             │             │
     │         ┌────┴────┬────────┴────┬────────┘
     │         ▼         ▼             ▼
     │    ┌──────────┐ ┌──────────┐ ┌──────────┐
     │    │  Fund    │ │ Payment  │ │Notification│
     │    │ Balance  │ │ Service  │ │ Service  │
     │    └────┬─────┘ └────┬─────┘ └────┬─────┘
     │         │            │            │
     └─────────┴────────────┴────────────┤
                                         │
                                         ▼
                                  ┌──────────┐
                                  │  Audit   │
                                  │ Service  │
                                  └──────────┘
                                         │
                                         ▼
                                  ┌──────────┐
                                  │PostgreSQL│
                                  │Databases │
                                  └──────────┘
```

## 5. Event-Driven Architecture

```
Event Producers                Events                Event Consumers
────────────────              ───────               ─────────────────

┌──────────────┐                                   ┌──────────────┐
│Identity Svc  │──┐                           ┌───│InvestorProfile│
└──────────────┘  │                           │   └──────────────┘
                  │    UserCreated            │
                  ├──────────────────────────►├───┬─────────────┐
                  │    UserUpdated            │   │ eKYC Svc    │
┌──────────────┐  │                           │   └─────────────┘
│Investor Prof │──┤                           │
└──────────────┘  │    InvestorCreated        │   ┌─────────────┐
                  ├──────────────────────────►├───│Compliance   │
┌──────────────┐  │    InvestorActivated      │   └─────────────┘
│eKYC Service  │──┤                           │
└──────────────┘  │    EkycCompleted          │   ┌─────────────┐
                  ├──────────────────────────►├───│Notification │
┌──────────────┐  │    EkycFailed             │   │  Service    │
│Compliance    │──┤                           │   └─────────────┘
└──────────────┘  │    ComplianceApproved     │
                  ├──────────────────────────►├───┬─────────────┐
┌──────────────┐  │    ComplianceRejected     │   │Audit Service│
│Payment Svc   │──┤                           │   └─────────────┘
└──────────────┘  │    PaymentCompleted       │
                  ├──────────────────────────►│   ┌─────────────┐
┌──────────────┐  │    PaymentFailed          └───│Fund Balance │
│Fund Balance  │──┤                               └─────────────┘
└──────────────┘  │    BalanceUpdated
                  │
                  └────► RabbitMQ Event Bus ◄────
```

## 6. Database Schema Relationships

```
┌─────────────────────────────────────────────────────────────────┐
│                      Service Boundaries                          │
└─────────────────────────────────────────────────────────────────┘

┌──────────────────┐          ┌──────────────────┐
│ Identity DB      │          │ Investor DB      │
├──────────────────┤          ├──────────────────┤
│ • Users          │          │ • Investors      │
│ • Roles          │          │ • BankAccounts   │
│ • Permissions    │──────────│ • FK: UserId     │
│ • UserTokens     │  Logical │                  │
└──────────────────┘  Link    └──────────────────┘
                               │
                               │ Logical
                               │ Link
        ┌──────────────────────┴──────────────────┐
        │                                         │
        ▼                                         ▼
┌──────────────────┐          ┌──────────────────┐
│ eKYC DB          │          │ Compliance DB    │
├──────────────────┤          ├──────────────────┤
│ • Submissions    │          │ • Checks         │
│ • Documents      │          │ • Blacklist      │
│ • Results        │          │ • Reviews        │
│ • FK: InvestorId │          │ • FK: InvestorId │
└──────────────────┘          └──────────────────┘

┌──────────────────┐          ┌──────────────────┐
│ Fund Balance DB  │          │ Payment DB       │
├──────────────────┤          ├──────────────────┤
│ • Balances       │          │ • Transactions   │
│ • Transactions   │◄─────────┤ • SagaState      │
│ • NAV            │  Logical │ • FK: InvestorId │
│ • FK: InvestorId │  Link    └──────────────────┘
└──────────────────┘

┌──────────────────┐          ┌──────────────────┐
│ Notification DB  │          │ Audit DB         │
├──────────────────┤          ├──────────────────┤
│ • Notifications  │          │ • AuditLogs      │
│ • Templates      │          │ • EntityChanges  │
│ • Preferences    │          │ • SecurityEvents │
│ • FK: InvestorId │          │ • AllEntityIds   │
└──────────────────┘          └──────────────────┘

Note: FK relationships are logical only.
No direct database-to-database connections.
All cross-service data access via APIs/Events.
```

## 7. Deployment Architecture

```
┌───────────────────────────────────────────────────────────────┐
│                    Kubernetes Cluster                          │
│                                                                 │
│  ┌────────────────────────────────────────────────────────┐   │
│  │                  Ingress Controller                     │   │
│  │              (Load Balancer + TLS)                      │   │
│  └─────────────────────┬───────────────────────────────────┘   │
│                        │                                        │
│  ┌─────────────────────▼───────────────────────────────────┐   │
│  │              API Gateway (YARP)                          │   │
│  │          Replicas: 3 | CPU: 500m | Mem: 512Mi           │   │
│  └─────────────────────┬───────────────────────────────────┘   │
│                        │                                        │
│  ┌─────────────────────┴────────────────────────────┐          │
│  │                                                   │          │
│  ▼                                                   ▼          │
│  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────┐ │
│  │ Identity Service │  │ Investor Profile │  │ eKYC Service │ │
│  │ Replicas: 2      │  │ Replicas: 2      │  │ Replicas: 2  │ │
│  │ CPU: 500m        │  │ CPU: 500m        │  │ CPU: 1000m   │ │
│  │ Mem: 512Mi       │  │ Mem: 512Mi       │  │ Mem: 1Gi     │ │
│  └──────────────────┘  └──────────────────┘  └──────────────┘ │
│                                                                 │
│  ┌──────────────────┐  ┌──────────────────┐  ┌──────────────┐ │
│  │Compliance Service│  │Fund Balance Svc  │  │ Payment Svc  │ │
│  │ Replicas: 2      │  │ Replicas: 3      │  │ Replicas: 3  │ │
│  │ CPU: 500m        │  │ CPU: 1000m       │  │ CPU: 1000m   │ │
│  │ Mem: 512Mi       │  │ Mem: 1Gi         │  │ Mem: 1Gi     │ │
│  └──────────────────┘  └──────────────────┘  └──────────────┘ │
│                                                                 │
│  ┌──────────────────┐  ┌──────────────────┐                   │
│  │Notification Svc  │  │  Audit Service   │                   │
│  │ Replicas: 3      │  │ Replicas: 2      │                   │
│  │ CPU: 500m        │  │ CPU: 500m        │                   │
│  │ Mem: 512Mi       │  │ Mem: 1Gi         │                   │
│  └──────────────────┘  └──────────────────┘                   │
│                                                                 │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │              Infrastructure Services                      │  │
│  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐   │  │
│  │  │ PostgreSQL   │  │  RabbitMQ    │  │    Redis     │   │  │
│  │  │ StatefulSet  │  │ StatefulSet  │  │ StatefulSet  │   │  │
│  │  │ Replicas: 3  │  │ Replicas: 3  │  │ Replicas: 3  │   │  │
│  │  └──────────────┘  └──────────────┘  └──────────────┘   │  │
│  └──────────────────────────────────────────────────────────┘  │
└───────────────────────────────────────────────────────────────┘
```

## 8. Monitoring & Observability

```
┌──────────────────────────────────────────────────────────────┐
│                     Observability Stack                       │
└──────────────────────────────────────────────────────────────┘

                    ┌─────────────────┐
                    │  Applications   │
                    │  (All Services) │
                    └────────┬────────┘
                             │
                ┌────────────┼────────────┐
                │            │            │
         Logs   │     Metrics│     Traces │
                │            │            │
                ▼            ▼            ▼
         ┌──────────┐ ┌──────────┐ ┌──────────┐
         │ Seq/ELK  │ │Prometheus│ │  Jaeger  │
         │          │ │          │ │          │
         └────┬─────┘ └────┬─────┘ └────┬─────┘
              │            │            │
              └────────────┼────────────┘
                           │
                           ▼
                    ┌──────────┐
                    │ Grafana  │
                    │Dashboard │
                    └──────────┘
                           │
                           ▼
                    ┌──────────┐
                    │Alerting  │
                    │(Email,   │
                    │ Slack)   │
                    └──────────┘
```

## 9. Security Layers

```
┌──────────────────────────────────────────────────────────────┐
│ Layer 1: Network Security                                     │
│  • Firewall rules                                             │
│  • TLS/SSL encryption                                         │
│  • VPN for admin access                                       │
└──────────────────────────────────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│ Layer 2: API Gateway                                          │
│  • JWT validation                                             │
│  • Rate limiting                                              │
│  • IP whitelisting/blacklisting                               │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│ Layer 3: Service-Level Security                               │
│  • Authorization policies                                     │
│  • Permission checks                                          │
│  • Data validation                                            │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│ Layer 4: Data Security                                        │
│  • Encryption at rest                                         │
│  • PII masking in logs                                        │
│  • Audit logging                                              │
└──────────────────────────────────────────────────────────────┘
```

## 10. CI/CD Pipeline

```
┌─────────────┐
│ Git Push    │
└──────┬──────┘
       │
       ▼
┌──────────────────┐
│ Build Stage      │
│ • Restore deps   │
│ • Compile code   │
│ • Run tests      │
└────────┬─────────┘
         │
    Pass │
         ▼
┌──────────────────┐
│ Quality Gate     │
│ • Code coverage  │
│ • Code analysis  │
│ • Security scan  │
└────────┬─────────┘
         │
    Pass │
         ▼
┌──────────────────┐
│ Docker Build     │
│ • Build image    │
│ • Tag image      │
│ • Push to registry│
└────────┬─────────┘
         │
         ▼
┌──────────────────┐
│ Deploy to Dev    │
│ • Kubectl apply  │
│ • Health checks  │
└────────┬─────────┘
         │
    Pass │
         ▼
┌──────────────────┐
│ Integration Test │
│ • E2E tests      │
│ • Load tests     │
└────────┬─────────┘
         │
    Pass │
         ▼
┌──────────────────┐
│ Deploy to Stage  │
│ • Manual approve │
└────────┬─────────┘
         │
   Approve
         ▼
┌──────────────────┐
│ Deploy to Prod   │
│ • Blue/Green     │
│ • Health checks  │
│ • Rollback ready │
└──────────────────┘
```

## Conclusion

These diagrams provide a comprehensive visual overview of the Investor Management Services architecture, covering:
- Service interactions
- Data flows
- Event-driven patterns
- Deployment topology
- Security layers
- CI/CD processes

Use these diagrams in combination with the detailed documentation in each service's README file.
