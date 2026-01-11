# Fund Balance Service

## Overview
This service manages fund certificate balances, NAV calculations, and transaction history using ASP.NET Core Minimal API for high performance.

## Technology Stack
- **Framework**: ASP.NET Core Minimal API
- **Database**: PostgreSQL + Dapper (for performance)
- **Communication**: gRPC (primary) + REST API
- **Caching**: Redis
- **Event Bus**: RabbitMQ

## Key Features
- Fund balance queries (high-performance)
- Real-time NAV calculation
- Transaction history tracking
- Portfolio valuation
- Multi-fund support
- High-throughput read operations
- Redis caching for NAV data

## API Endpoints

### REST APIs
```
GET /api/funds/balances?investorId={id}
GET /api/funds/nav/{fundId}
GET /api/funds/transactions/{investorId}
GET /api/funds/portfolio/{investorId}
GET /api/funds/{fundId}/performance
```

### gRPC Services
```protobuf
service FundBalanceService {
  rpc GetBalance(BalanceRequest) returns (BalanceResponse);
  rpc GetNAV(NAVRequest) returns (NAVResponse);
  rpc GetTransactions(TransactionRequest) returns (TransactionResponse);
}
```

## Database Tables
- FundBalances
  - BalanceId (PK)
  - InvestorId (FK)
  - FundId (FK)
  - CertificateCount
  - CurrentValue
  - LastUpdated

- FundTransactions
  - TransactionId (PK)
  - InvestorId (FK)
  - FundId (FK)
  - TransactionType (Buy, Sell, Dividend)
  - CertificateAmount
  - NAVAtTransaction
  - TotalValue
  - TransactionDate

- FundNAV
  - NAVId (PK)
  - FundId (FK)
  - NAVValue
  - Date
  - TotalAssets
  - TotalLiabilities

## Events Subscribed
- TransactionCompleted
- PaymentConfirmed
- NAVCalculated

## Performance Optimizations
- Dapper for raw SQL queries (lower overhead than EF Core)
- Redis caching for NAV data (15-minute TTL)
- Read replicas support
- Stateless design for horizontal scaling
- Connection pooling
- Bulk query operations

## Dependencies
- Dapper
- StackExchange.Redis
- Npgsql
- Grpc.AspNetCore
- MassTransit (for RabbitMQ)

## Integration Points
- Market Data Service (for NAV calculation)
- Transaction Processing Service
- Payment Integration Service

## Status
🚧 Setup phase - Not implemented yet
