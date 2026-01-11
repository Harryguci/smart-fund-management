# SFMS Investor Management - Infrastructure Setup Guide

## Overview

This guide will help you set up the local development infrastructure for the SFMS Investor Management Module using Docker Compose.

## Architecture Summary

The Investor Management Module consists of **8 microservices**:

### ABP Framework Services (5)
1. **IdentityService** - Authentication & Authorization
2. **InvestorProfileService** - Investor Profile Management
3. **EkycService** - eKYC Verification
4. **ComplianceService** - AML/PEP Screening
5. **AuditService** - Audit & Logging

### Minimal API Services (3)
6. **FundBalanceService** - High-Performance Balance Queries
7. **PaymentService** - Payment Processing with Saga
8. **NotificationService** - Multi-Channel Notifications

## Infrastructure Components

The Docker Compose setup includes:

### Core Services (Required)
- **PostgreSQL 14** - Database (8 separate databases, one per service)
- **Redis 7** - Caching and distributed locking
- **RabbitMQ 3.12** - Message broker for event-driven communication

### Management Tools (Optional - use profile: `tools`)
- **pgAdmin** - PostgreSQL management interface
- **Redis Commander** - Redis management interface

### Observability Stack (Optional - use profile: `observability`)
- **Seq** - Structured logging and search
- **Jaeger** - Distributed tracing
- **Prometheus** - Metrics collection
- **Grafana** - Metrics visualization

## Prerequisites

Before you begin, ensure you have installed:

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (version 20.10+)
- [Docker Compose](https://docs.docker.com/compose/install/) (version 2.0+)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Git](https://git-scm.com/downloads)

### System Requirements

- **RAM**: Minimum 8GB (16GB recommended)
- **Disk Space**: 10GB free space
- **OS**: Windows 10/11, macOS, or Linux

## Quick Start

### 1. Clone and Navigate to the Project

```bash
cd e:\final_project\SmartFund\modules\InvestorManagement
```

### 2. Configure Environment Variables

Copy the example environment file and customize it:

```bash
# Windows (Command Prompt)
copy .env.example .env

# Windows (PowerShell)
Copy-Item .env.example .env

# Linux/macOS
cp .env.example .env
```

Edit the `.env` file and update any necessary values (defaults are suitable for local development).

### 3. Start Core Infrastructure

Start only the essential services (PostgreSQL, Redis, RabbitMQ):

```bash
docker-compose up -d
```

This will:
- Pull required Docker images
- Create 8 PostgreSQL databases
- Start Redis cache
- Start RabbitMQ message broker
- Create necessary networks and volumes

### 4. Verify Services are Running

```bash
docker-compose ps
```

You should see all services with status "Up":

```
NAME                IMAGE                              STATUS
sfms-postgres       postgres:14-alpine                 Up (healthy)
sfms-redis          redis:7-alpine                     Up (healthy)
sfms-rabbitmq       rabbitmq:3.12-management-alpine    Up (healthy)
```

### 5. Access Management Interfaces

- **RabbitMQ Management**: http://localhost:15672
  - Username: `sfms`
  - Password: `changeme_rabbit`

### 6. Verify Database Creation

Connect to PostgreSQL and check databases:

```bash
docker exec -it sfms-postgres psql -U sfms -d postgres
```

List databases:
```sql
\l
```

You should see:
- `sfms_identity`
- `sfms_investor_profile`
- `sfms_ekyc`
- `sfms_compliance`
- `sfms_fund_balance`
- `sfms_payment`
- `sfms_notification`
- `sfms_audit`

Exit PostgreSQL:
```sql
\q
```

## Advanced Setup

### Start with Management Tools

To include pgAdmin and Redis Commander:

```bash
docker-compose --profile tools up -d
```

Access:
- **pgAdmin**: http://localhost:5050
  - Email: `admin@sfms.local`
  - Password: `admin`

- **Redis Commander**: http://localhost:8081

### Start with Observability Stack

To include full observability (Seq, Jaeger, Prometheus, Grafana):

```bash
docker-compose --profile observability up -d
```

Access:
- **Seq**: http://localhost:5341
- **Jaeger UI**: http://localhost:16686
- **Prometheus**: http://localhost:9090
- **Grafana**: http://localhost:3000
  - Username: `admin`
  - Password: `admin`

### Start Everything

To start all services including tools and observability:

```bash
docker-compose --profile tools --profile observability up -d
```

## Configuration Details

### PostgreSQL Configuration

- **Port**: 5432
- **Username**: `sfms`
- **Password**: `changeme_postgres`
- **Databases**: 8 databases (one per service)

Connection string format:
```
Host=localhost;Port=5432;Database=sfms_[service];User Id=sfms;Password=changeme_postgres;
```

### Redis Configuration

- **Port**: 6379
- **Password**: `changeme_redis`

Connection string:
```
localhost:6379,password=changeme_redis,defaultDatabase=0
```

### RabbitMQ Configuration

- **AMQP Port**: 5672
- **Management Port**: 15672
- **Username**: `sfms`
- **Password**: `changeme_rabbit`
- **Virtual Host**: `sfms`

Connection string:
```
amqp://sfms:changeme_rabbit@localhost:5672/sfms
```

## Database Schema

Each service has its own database with a dedicated schema:

| Service | Database | Schema | Purpose |
|---------|----------|--------|---------|
| Identity | `sfms_identity` | `identity` | Users, roles, permissions |
| Investor Profile | `sfms_investor_profile` | `investor` | Investor data, bank accounts |
| eKYC | `sfms_ekyc` | `ekyc` | Verification documents, results |
| Compliance | `sfms_compliance` | `compliance` | AML/PEP checks, risk scoring |
| Fund Balance | `sfms_fund_balance` | `fund_balance` | Balances, transactions, NAV |
| Payment | `sfms_payment` | `payment` | Payment transactions, saga state |
| Notification | `sfms_notification` | `notification` | Notification queue, templates |
| Audit | `sfms_audit` | `audit` | Audit logs, entity changes |

## Service Ports

When you run the actual microservices, they will use these ports:

| Service | Port | Framework |
|---------|------|-----------|
| API Gateway | 5000 | YARP |
| Identity Service | 5001 | ABP |
| Investor Profile Service | 5002 | ABP |
| eKYC Service | 5003 | ABP |
| Compliance Service | 5004 | ABP |
| Audit Service | 5005 | ABP |
| Fund Balance Service | 5006 | Minimal API |
| Payment Service | 5007 | Minimal API |
| Notification Service | 5008 | Minimal API |

## Common Operations

### View Logs

View logs for all services:
```bash
docker-compose logs -f
```

View logs for a specific service:
```bash
docker-compose logs -f postgres
docker-compose logs -f redis
docker-compose logs -f rabbitmq
```

### Stop Services

Stop all services:
```bash
docker-compose down
```

Stop and remove volumes (WARNING: This will delete all data):
```bash
docker-compose down -v
```

### Restart Services

Restart all services:
```bash
docker-compose restart
```

Restart a specific service:
```bash
docker-compose restart postgres
```

### Update Services

Pull latest images:
```bash
docker-compose pull
```

Rebuild and restart:
```bash
docker-compose up -d --build
```

## Data Persistence

All data is persisted in Docker volumes:

- `postgres_data` - PostgreSQL databases
- `redis_data` - Redis cache
- `rabbitmq_data` - RabbitMQ queues and messages
- `pgadmin_data` - pgAdmin configuration
- `seq_data` - Seq logs
- `prometheus_data` - Prometheus metrics
- `grafana_data` - Grafana dashboards

### Backup PostgreSQL Data

```bash
# Backup all databases
docker exec sfms-postgres pg_dumpall -U sfms > backup_all_$(date +%Y%m%d_%H%M%S).sql

# Backup specific database
docker exec sfms-postgres pg_dump -U sfms sfms_identity > backup_identity_$(date +%Y%m%d_%H%M%S).sql
```

### Restore PostgreSQL Data

```bash
# Restore all databases
docker exec -i sfms-postgres psql -U sfms < backup_all_20260111_120000.sql

# Restore specific database
docker exec -i sfms-postgres psql -U sfms sfms_identity < backup_identity_20260111_120000.sql
```

## Troubleshooting

### Port Already in Use

If you get port conflict errors:

1. Check what's using the port:
   ```bash
   # Windows
   netstat -ano | findstr :5432

   # Linux/macOS
   lsof -i :5432
   ```

2. Either stop the conflicting service or change the port in `docker-compose.yml`

### Container Won't Start

Check container logs:
```bash
docker-compose logs [service-name]
```

### Database Connection Issues

1. Verify PostgreSQL is running:
   ```bash
   docker-compose ps postgres
   ```

2. Test connection:
   ```bash
   docker exec -it sfms-postgres psql -U sfms -d postgres -c "SELECT version();"
   ```

### RabbitMQ Connection Issues

1. Check RabbitMQ is healthy:
   ```bash
   docker-compose ps rabbitmq
   ```

2. View RabbitMQ logs:
   ```bash
   docker-compose logs rabbitmq
   ```

### Redis Connection Issues

Test Redis connection:
```bash
docker exec -it sfms-redis redis-cli -a changeme_redis ping
```

### Out of Memory

If Docker runs out of memory:

1. Increase Docker Desktop memory allocation (Settings → Resources → Memory)
2. Close unnecessary services:
   ```bash
   docker-compose --profile observability down
   ```

### Reset Everything

To completely reset the infrastructure:

```bash
# Stop and remove everything
docker-compose down -v

# Remove all SFMS-related images (optional)
docker images | grep sfms | awk '{print $3}' | xargs docker rmi

# Start fresh
docker-compose up -d
```

## Network Configuration

All services communicate via the `sfms-network` bridge network with subnet `172.28.0.0/16`.

To inspect the network:
```bash
docker network inspect sfms-investor-management_sfms-network
```

## Security Notes

### For Development Only

The credentials in this setup are for **LOCAL DEVELOPMENT ONLY**. Never use these in production:

- PostgreSQL password: `changeme_postgres`
- Redis password: `changeme_redis`
- RabbitMQ password: `changeme_rabbit`

### Production Considerations

For production deployment:

1. Use strong, randomly generated passwords
2. Store secrets in a secure vault (Azure Key Vault, AWS Secrets Manager, HashiCorp Vault)
3. Enable SSL/TLS for all connections
4. Use managed database services (Azure Database for PostgreSQL, AWS RDS)
5. Implement network isolation and firewall rules
6. Enable audit logging
7. Regular security updates and patches

## Next Steps

After setting up the infrastructure:

1. **Review Documentation**: Read [ARCHITECTURE.md](services/ARCHITECTURE.md) for system design
2. **Initialize Projects**: Follow [QUICKSTART.md](services/QUICKSTART.md) to create service projects
3. **Implement Services**: Start with IdentityService, then InvestorProfileService
4. **Run Migrations**: Create and run database migrations for each service
5. **Test Connectivity**: Verify services can connect to infrastructure
6. **Set Up CI/CD**: Configure build and deployment pipelines

## Resources

### Official Documentation
- [Docker Documentation](https://docs.docker.com/)
- [PostgreSQL Documentation](https://www.postgresql.org/docs/)
- [Redis Documentation](https://redis.io/documentation)
- [RabbitMQ Documentation](https://www.rabbitmq.com/documentation.html)

### SFMS Documentation
- [Architecture Overview](services/ARCHITECTURE.md)
- [Service Summary](services/SERVICE_SUMMARY.md)
- [Quick Start Guide](services/QUICKSTART.md)
- [Tech Stack Details](docs/technical/tech_stack.md)

## Support

For issues or questions:

1. Check this documentation
2. Review service-specific README files in `services/[ServiceName]/README.md`
3. Inspect Docker logs: `docker-compose logs -f`
4. Check Docker Desktop dashboard for resource usage

## Contributing

When modifying infrastructure:

1. Update `docker-compose.yml` with changes
2. Update this documentation
3. Test changes locally
4. Update `.env.example` if new variables are added
5. Document breaking changes

## License

This infrastructure configuration is part of the SFMS project.

---

**Last Updated**: 2026-01-11
**Version**: 1.0.0
**Maintainer**: SFMS Development Team
