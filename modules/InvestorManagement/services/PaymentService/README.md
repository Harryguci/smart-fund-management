# Payment Integration Service

## Overview
This service handles payment processing, bank integration, deposit/withdrawal operations, and transaction management using ASP.NET Core Minimal API with Saga pattern for reliability.

## Technology Stack
- **Framework**: ASP.NET Core Minimal API
- **Database**: PostgreSQL + Dapper
- **Communication**: gRPC (primary) + REST API
- **Event Bus**: RabbitMQ
- **Pattern**: Saga for distributed transactions
- **Idempotency**: Redis-based deduplication

## Key Features
- Deposit processing
- Withdrawal processing
- Bank account verification
- Transaction status tracking
- Idempotent operations
- Saga orchestration for complex workflows
- Retry mechanism with exponential backoff
- Payment reconciliation

## API Endpoints

### REST APIs
```
POST /api/payments/deposit
POST /api/payments/withdraw
GET  /api/payments/status/{transactionId}
GET  /api/payments/history/{investorId}
POST /api/payments/verify-bank-account
POST /api/payments/cancel/{transactionId}
```

### gRPC Services
```protobuf
service PaymentService {
  rpc InitiateDeposit(DepositRequest) returns (DepositResponse);
  rpc InitiateWithdrawal(WithdrawalRequest) returns (WithdrawalResponse);
  rpc GetPaymentStatus(StatusRequest) returns (StatusResponse);
}
```

## Database Tables
- PaymentTransactions
  - TransactionId (PK)
  - InvestorId (FK)
  - BankAccountId (FK)
  - Type (Deposit, Withdrawal)
  - Amount
  - Currency
  - Status (Pending, Processing, Completed, Failed, Cancelled)
  - IdempotencyKey
  - InitiatedAt
  - CompletedAt
  - RetryCount
  - ExternalTransactionId

- PaymentSagaState
  - SagaId (PK)
  - TransactionId (FK)
  - CurrentStep
  - Status
  - CompensationData (JSON)
  - CreatedAt
  - UpdatedAt

## Saga Steps

### Deposit Flow
1. Validate investor account
2. Verify bank account
3. Initiate bank transfer
4. Update fund balance
5. Send notification

### Withdrawal Flow
1. Validate investor account
2. Check fund balance
3. Lock fund balance
4. Initiate bank transfer
5. Update fund balance
6. Send notification

## Events Published
- PaymentInitiated
- PaymentCompleted
- PaymentFailed
- PaymentCancelled
- DepositConfirmed
- WithdrawalConfirmed

## Events Subscribed
- BankTransferCompleted
- BankTransferFailed
- InvestorStatusChanged

## Idempotency Strategy
- Redis-based idempotency key tracking (24-hour TTL)
- Duplicate request detection
- Safe retry mechanism

## Retry Policy
- Maximum 3 retries
- Exponential backoff (1s, 2s, 4s)
- Circuit breaker for external services
- Dead letter queue for failed transactions

## External Integrations
- Banking APIs
- Payment gateway providers
- ACH/SWIFT systems

## Performance Features
- Async processing
- Stateless design
- Connection pooling
- Bulk transaction support

## Security
- PCI DSS compliance considerations
- Encrypted sensitive data
- Rate limiting
- Transaction amount limits

## Dependencies
- Dapper
- StackExchange.Redis
- Grpc.AspNetCore
- MassTransit (Saga support)
- Polly (Retry/Circuit breaker)

## Status
🚧 Setup phase - Not implemented yet
