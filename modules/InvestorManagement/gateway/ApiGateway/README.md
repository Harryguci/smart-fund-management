# SFMS API Gateway

A centralized API Gateway using **YARP (Yet Another Reverse Proxy)** for the SFMS InvestorManagement module.

**Built with**: .NET 10.0

## Overview

The API Gateway provides:
- **Unified Routing**: Single entry point for all microservices
- **JWT Authentication**: Token validation via IdentityService
- **Rate Limiting**: Protection against abuse (100 req/min per IP)
- **Observability**: Structured logging with Serilog, distributed tracing with OpenTelemetry
- **Health Checks**: Service availability monitoring
- **Security Headers**: HTTPS enforcement, CORS, security headers

## Architecture

```
Client → API Gateway (YARP) → Backend Services
         :5000/:5001        (Identity, InvestorProfile, eKYC, etc.)
```

## Features

### 1. Reverse Proxy (YARP)
- Routes requests to appropriate backend services
- Path transformation
- Header manipulation
- Load balancing (future)

### 2. Authentication & Authorization
- JWT Bearer token validation
- Integration with IdentityService (https://localhost:44367)
- Authorization policies:
  - `RequireAuthenticated`: All authenticated users
  - `AdminOnly`: Admin users only
  - `InvestorOnly`: Investor users only

### 3. Rate Limiting
- **Global**: 100 requests/minute per IP
- **Login**: 5 requests/minute
- **Register**: 3 requests/minute
- Whitelisted: `/health`, `/health-status`, `/swagger/*`

### 4. CORS
- Allowed origins: `http://localhost:3000`, `https://localhost:3000`
- Allowed methods: GET, POST, PUT, DELETE, PATCH
- Credentials: Enabled
- Exposed headers: `X-Total-Count`, `X-Request-Id`

### 5. Logging
- Structured logging with Serilog
- Log levels: Information (default), Debug (development)
- Output: Console + File (`logs/gateway-.log`)
- Enrichment: Request ID, User ID, Service name, Latency

### 6. Distributed Tracing
- OpenTelemetry integration
- Trace sources: ASP.NET Core, YARP
- Exporters: Console (development), Jaeger (production - future)

### 7. Health Checks
- `/health`: Gateway health
- `/health-status`: Backend services health
- Monitors all configured backend services
- Active health checks every 30 seconds

### 8. Security
- HTTPS enforcement
- Security headers:
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `X-XSS-Protection: 1; mode=block`
  - `Content-Security-Policy: default-src 'self'`

## Routes

### Identity Service
- **Pattern**: `/api/identity/{**catch-all}`
- **Backend**: `https://localhost:44367`
- **Auth**: Public (login/register), Authenticated (profile)

### Investor Profile Service
- **Pattern**: `/api/investors/{**catch-all}`
- **Backend**: `https://localhost:44366`
- **Auth**: Required

### eKYC Service
- **Pattern**: `/api/ekyc/{**catch-all}`
- **Backend**: `https://localhost:44368`
- **Auth**: Required

### Compliance Service
- **Pattern**: `/api/compliance/{**catch-all}`
- **Backend**: `https://localhost:44369`
- **Auth**: Required

### Audit Service
- **Pattern**: `/api/audit/{**catch-all}`
- **Backend**: `https://localhost:44370`
- **Auth**: Admin only

### Fund Balance Service
- **Pattern**: `/api/fund-balance/{**catch-all}`
- **Backend**: `https://localhost:44371`
- **Auth**: Required

### Payment Service
- **Pattern**: `/api/payments/{**catch-all}`
- **Backend**: `https://localhost:44372`
- **Auth**: Required

### Notification Service
- **Pattern**: `/api/notifications/{**catch-all}`
- **Backend**: `https://localhost:44373`
- **Auth**: Required

## Configuration

### Development
- **URL**: `https://localhost:5000` (HTTPS), `http://localhost:5001` (HTTP)
- **JWT**: `RequireHttpsMetadata: false`
- **Logging**: Debug level

### Production
- **URL**: Configured via environment variables
- **JWT**: `RequireHttpsMetadata: true`
- **Backend URLs**: Kubernetes service DNS (e.g., `http://identity-service:80`)

## Running the Gateway

### Prerequisites
1. .NET 10.0 SDK
2. Backend services running (IdentityService at minimum)

### Start the Gateway

```bash
cd modules/InvestorManagement/gateway/ApiGateway
dotnet run
```

### Access

- **Gateway**: `https://localhost:5000`
- **Swagger UI**: `https://localhost:5000/swagger`
- **Health**: `https://localhost:5000/health`
- **Health Status**: `https://localhost:5000/health-status`

## Usage Examples

### 1. Login via Gateway

```bash
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'
```

### 2. Access Protected Resource

```bash
curl https://localhost:5000/api/investors/v1/profiles \
  -H "Authorization: Bearer {token}"
```

### 3. Check Gateway Health

```bash
curl https://localhost:5000/health
```

### 4. Check Backend Services Health

```bash
curl https://localhost:5000/health-status
```

## Custom Headers

The gateway adds the following headers to all requests:

- `X-Gateway-Version`: Gateway version (1.0)
- `X-Request-Timestamp`: Request timestamp
- `X-Gateway-Request-Id`: Correlation ID for tracing
- `X-User-Id`: Authenticated user ID (if authenticated)
- `X-Forwarded-For`: Original client IP

## Middleware Pipeline

1. Exception Handling
2. Request Logging
3. Rate Limiting
4. Authentication
5. Authorization
6. YARP Reverse Proxy

## Project Structure

```
ApiGateway/
├── Program.cs                          # Main configuration
├── appsettings.json                    # Base configuration
├── appsettings.Development.json        # Development overrides
├── appsettings.Production.json         # Production overrides
├── Middleware/
│   ├── RequestLoggingMiddleware.cs    # Request/response logging
│   └── ExceptionHandlingMiddleware.cs  # Global error handling
└── HealthChecks/
    └── ServiceHealthCheck.cs           # Backend service health checks
```

## Monitoring

### Logs
- Location: `logs/gateway-{date}.log`
- Format: `{Timestamp} [{Level}] {Message} {Exception}`
- Rotation: Daily

### Health Checks
- Gateway health: `/health`
- Backend services: `/health-status`
- Frequency: Every 30 seconds
- Timeout: 5 seconds

### Metrics (Future)
- Requests/second
- Response time (P50, P95, P99)
- Error rate (4xx, 5xx)
- Backend service health

## Troubleshooting

### Gateway Won't Start

1. Check port availability: `netstat -ano | findstr :5000`
2. Verify backend services are running
3. Check logs: `logs/gateway-{date}.log`

### Authentication Fails

1. Verify IdentityService is running: `https://localhost:44367/health-status`
2. Check JWT configuration in `appsettings.json`
3. Verify token format and expiration

### Rate Limit Exceeded

- Wait 1 minute or contact admin to whitelist your IP
- Check `IpRateLimiting` configuration

### Backend Service Unavailable

1. Check service health: `curl https://localhost:5000/health-status`
2. Verify service is running on configured port
3. Check firewall/network connectivity

## Development

### Build

```bash
dotnet build
```

### Run

```bash
dotnet run
```

### Run with Environment

```bash
dotnet run --environment Production
```

## Docker (Future)

### Build Image

```bash
docker build -t sfms/api-gateway:latest .
```

### Run Container

```bash
docker run -d -p 5000:80 -p 5001:443 sfms/api-gateway:latest
```

## Next Steps

1. **Phase 2**: Add OpenTelemetry Jaeger exporter for production
2. **Phase 3**: Implement Redis for distributed rate limiting
3. **Phase 4**: Add API versioning strategy
4. **Phase 5**: Integrate with Kubernetes service discovery
5. **Phase 6**: Add GraphQL gateway support

## Support

For issues or questions, contact the SFMS development team.

## License

SFMS Internal Use Only
