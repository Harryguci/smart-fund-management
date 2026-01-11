# Quick Start Guide - Investor Management Services

## Directory Structure

```
services/
├── ARCHITECTURE.md          # Detailed architecture documentation
├── README.md               # Service overview
├── QUICKSTART.md          # This file
│
├── IdentityService/        # ABP Framework
│   └── README.md          # Service documentation
│
├── InvestorProfileService/ # ABP Framework
│   └── README.md
│
├── EkycService/           # ABP Framework
│   └── README.md
│
├── ComplianceService/     # ABP Framework
│   └── README.md
│
├── AuditService/          # ABP Framework
│   └── README.md
│
├── FundBalanceService/    # Minimal API
│   └── README.md
│
├── PaymentService/        # Minimal API
│   └── README.md
│
└── NotificationService/   # Minimal API
    └── README.md
```

## Prerequisites

### For ABP Framework Services

- .NET 10.0 SDK or later
- PostgreSQL 14+
- ABP CLI (`dotnet tool install -g Volo.Abp.Cli`)
- Visual Studio 2022 or JetBrains Rider

### For Minimal API Services

- .NET 10.0 SDK or later
- PostgreSQL 14+
- Redis (for caching)
- Visual Studio 2022 or JetBrains Rider

### Infrastructure

- Docker & Docker Compose (recommended for local development)
- RabbitMQ (for event bus)
- PostgreSQL (one database per service)

## Getting Started

### Step 1: Set Up Infrastructure

Create a `docker-compose.yml` file for local development:

```yaml
version: "3.8"

services:
  postgres:
    image: postgres:14
    environment:
      POSTGRES_USER: sfms
      POSTGRES_PASSWORD: sfms_dev
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"

  rabbitmq:
    image: rabbitmq:3-management
    ports:
      - "5672:5672"
      - "15672:15672"
    environment:
      RABBITMQ_DEFAULT_USER: sfms
      RABBITMQ_DEFAULT_PASS: sfms_dev

volumes:
  postgres_data:
```

Start infrastructure:

```bash
docker-compose up -d
```

### Step 2: Initialize ABP Framework Services

For each ABP service (Identity, InvestorProfile, Ekyc, Compliance, Audit):

```bash
cd services/[ServiceName]

# Create ABP application
abp new SFMS.[ServiceName] -t app -u mvc -d ef -dbms PostgreSQL

# Or for a microservice template
abp new SFMS.[ServiceName] -t microservice-service -d ef -dbms PostgreSQL
```

### Step 3: Initialize Minimal API Services

For each Minimal API service (FundBalance, Payment, Notification):

```bash
cd services/[ServiceName]

# Create minimal API project
dotnet new web -n SFMS.[ServiceName]

# Add required packages
dotnet add package Npgsql
dotnet add package Dapper
dotnet add package StackExchange.Redis
dotnet add package Grpc.AspNetCore
dotnet add package MassTransit.RabbitMQ
```

### Step 4: Configure Connection Strings

Each service needs its own database. Create databases:

```sql
CREATE DATABASE sfms_identity;
CREATE DATABASE sfms_investor_profile;
CREATE DATABASE sfms_ekyc;
CREATE DATABASE sfms_compliance;
CREATE DATABASE sfms_fund_balance;
CREATE DATABASE sfms_payment;
CREATE DATABASE sfms_notification;
CREATE DATABASE sfms_audit;
```

Update `appsettings.json` for each service:

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=sfms_[service];User Id=sfms;Password=sfms_dev;"
  },
  "Redis": {
    "Configuration": "localhost:6379"
  },
  "RabbitMQ": {
    "Host": "localhost",
    "Port": 5672,
    "Username": "sfms",
    "Password": "sfms_dev"
  }
}
```

### Step 5: Define gRPC Contracts

Create a shared contracts project:

```bash
dotnet new classlib -n SFMS.Contracts
```

Add proto files for inter-service communication:

```protobuf
// contracts/fund_balance.proto
syntax = "proto3";

package sfms.fundbalance;

service FundBalanceService {
  rpc GetBalance(BalanceRequest) returns (BalanceResponse);
  rpc GetNAV(NAVRequest) returns (NAVResponse);
}

message BalanceRequest {
  string investor_id = 1;
  string fund_id = 2;
}

message BalanceResponse {
  double balance = 1;
  double current_value = 2;
}
```

### Step 6: Run Services

Each service can be run independently:

```bash
cd services/[ServiceName]
dotnet run
```

Or use a solution-level run configuration in your IDE.

## Development Workflow

### 1. Service Development Order (Recommended)

1. **IdentityService** - Start here (authentication required by all)
2. **InvestorProfileService** - Core domain entity
3. **AuditService** - Enable logging early
4. **EkycService** - Investor verification
5. **ComplianceService** - Depends on eKYC
6. **FundBalanceService** - Core financial service
7. **PaymentService** - Transaction processing
8. **NotificationService** - Last (depends on events from others)

### 2. Database Migrations

For ABP services:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

For Minimal API services, use migration scripts or tools like FluentMigrator.

### 3. Testing

Each service should have:

- Unit tests for business logic
- Integration tests for database operations
- Contract tests for API contracts

```bash
cd services/[ServiceName].Tests
dotnet test
```

### 4. API Documentation

ABP services automatically generate Swagger UI at:

```
https://localhost:[port]/swagger
```

For Minimal API services, add Swashbuckle:

```bash
dotnet add package Swashbuckle.AspNetCore
```

## Common Patterns

### Event Publishing (RabbitMQ)

In ABP services:

```csharp
await _distributedEventBus.PublishAsync(new InvestorCreatedEto
{
    InvestorId = investor.Id,
    Email = investor.Email
});
```

In Minimal API services:

```csharp
await _publishEndpoint.Publish(new InvestorCreatedEvent
{
    InvestorId = investorId,
    Email = email
});
```

### gRPC Client Usage

```csharp
var client = GrpcClientFactory.Create<FundBalanceService.FundBalanceServiceClient>();
var response = await client.GetBalanceAsync(new BalanceRequest
{
    InvestorId = "123"
});
```

### Redis Caching

```csharp
await _cache.SetStringAsync($"nav:{fundId}",
    JsonSerializer.Serialize(navData),
    new DistributedCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
    });
```

## Monitoring

### Health Checks

All services expose health check endpoints:

- `GET /health` - Overall health
- `GET /health/ready` - Readiness probe
- `GET /health/live` - Liveness probe

### Logs

Structured logging with Serilog:

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": { "path": "logs/log-.txt", "rollingInterval": "Day" }
      }
    ]
  }
}
```

## Troubleshooting

### Common Issues

1. **Port conflicts**: Each service needs a unique port
2. **Database connection failures**: Ensure PostgreSQL is running
3. **RabbitMQ connection issues**: Check RabbitMQ is accessible
4. **Redis connection failures**: Verify Redis is running

### Debug Mode

Run services with detailed logging:

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run
```

### Database Issues

Check connections:

```bash
psql -h localhost -U sfms -d sfms_identity
```

## Next Steps

1. Review [ARCHITECTURE.md](./ARCHITECTURE.md) for detailed design
2. Read individual service README files for specific implementation details
3. Check the tech stack documentation for technology choices
4. Review the BFD and microservices mapping documents

## Resources

- [ABP Framework Documentation](https://docs.abp.io/)
- [gRPC for .NET](https://docs.microsoft.com/en-us/aspnet/core/grpc/)
- [MassTransit Documentation](https://masstransit-project.com/)
- [Dapper Documentation](https://github.com/DapperLib/Dapper)
- [.NET Minimal APIs](https://docs.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis)

## Support

For questions or issues:

1. Check service-specific README files
2. Review architecture documentation
3. Consult technical design documents in `../docs/technical/`
