# Implementation Plan: YARP API Gateway for SFMS InvestorManagement Module

## Overview

This plan outlines the implementation of a centralized API Gateway using **YARP (Yet Another Reverse Proxy)** for the SFMS InvestorManagement module. The gateway will provide unified routing, authentication, rate limiting, and observability for all microservices.

---

## Background

### Current Architecture
- **8 Microservices** (2 implemented, 6 planned):
  - ABP Framework: IdentityService (44367), InvestorProfileService (44366), EkycService (44368), ComplianceService, AuditService
  - Minimal API: FundBalanceService, PaymentService, NotificationService
- **Direct access** via individual HTTPS ports (no gateway)
- **RabbitMQ** event bus for async communication
- **PostgreSQL** database-per-service pattern
- **OpenIddict** authentication in IdentityService

### What's Missing
❌ Centralized API Gateway
❌ Unified authentication layer
❌ Rate limiting & throttling
❌ Request/response logging
❌ API versioning strategy
❌ Single entry point for clients

---

## Implementation Approach

### Technology Stack
- **YARP**: Microsoft's reverse proxy library (lightweight, high-performance)
- **ASP.NET Core 8.0+**: Gateway host application
- **JWT Authentication**: Bearer token validation via IdentityService
- **Serilog**: Structured logging
- **OpenTelemetry**: Distributed tracing
- **Health Checks**: Service availability monitoring

### Architecture

```
┌─────────────────────────────────────────────────────────┐
│                 Client Applications                      │
│        (Web, Mobile, Admin Panel, Third-party)          │
└────────────────────┬────────────────────────────────────┘
                     │
                     ▼
┌─────────────────────────────────────────────────────────┐
│              YARP API Gateway                            │
│              https://localhost:5000                      │
│                                                           │
│  Features:                                               │
│  • JWT Authentication (via IdentityService)              │
│  • Rate Limiting (per client/endpoint)                   │
│  • Request/Response Logging                              │
│  • Health Checks                                         │
│  • CORS Configuration                                    │
│  • API Versioning (v1, v2)                              │
└────────────────────┬────────────────────────────────────┘
                     │
        ┌────────────┼────────────┬────────────┐
        ▼            ▼            ▼            ▼
┌──────────────┐ ┌────────────┐ ┌────────────┐ ┌────────────┐
│  Identity    │ │  Investor  │ │   eKYC     │ │ Compliance │
│  Service     │ │  Profile   │ │  Service   │ │  Service   │
│  :44367      │ │  :44366    │ │  :44368    │ │  :5004     │
└──────────────┘ └────────────┘ └────────────┘ └────────────┘
```

---

## Step-by-Step Implementation

### Phase 1: Project Setup (Gateway Core)

#### 1.1 Create YARP Gateway Project
**Location**: `modules/InvestorManagement/gateway/ApiGateway/`

**Steps**:
1. Create new ASP.NET Core Web API project:
   ```bash
   cd modules/InvestorManagement/gateway
   dotnet new web -n ApiGateway -f net8.0
   cd ApiGateway
   ```

2. Add required NuGet packages:
   ```bash
   dotnet add package Yarp.ReverseProxy
   dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
   dotnet add package Serilog.AspNetCore
   dotnet add package Serilog.Sinks.Console
   dotnet add package Serilog.Sinks.File
   dotnet add package AspNetCoreRateLimit
   dotnet add package OpenTelemetry.Exporter.Console
   dotnet add package OpenTelemetry.Extensions.Hosting
   dotnet add package OpenTelemetry.Instrumentation.AspNetCore
   ```

3. Project structure:
   ```
   ApiGateway/
   ├── Program.cs
   ├── appsettings.json
   ├── appsettings.Development.json
   ├── appsettings.Production.json
   ├── Middleware/
   │   ├── RequestLoggingMiddleware.cs
   │   └── ExceptionHandlingMiddleware.cs
   ├── Filters/
   │   └── YarpAuthenticationFilter.cs
   └── HealthChecks/
       └── ServiceHealthCheck.cs
   ```

#### 1.2 Configure Program.cs
**File**: `Program.cs`

**Key configurations**:
- YARP reverse proxy setup
- JWT authentication with IdentityService as authority
- Rate limiting (100 requests/min per client)
- CORS policy
- Health checks for all backend services
- Structured logging with Serilog
- OpenTelemetry tracing

#### 1.3 Configure appsettings.json
**File**: `appsettings.json`

**Sections**:
1. **ReverseProxy Configuration**:
   - Routes: Define URL patterns → service mappings
   - Clusters: Backend service endpoints
   - Transformations: Header manipulation, path rewriting

2. **Authentication**:
   - Authority: `https://localhost:44367` (IdentityService)
   - Audience: `SFMS.ApiGateway`
   - Token validation parameters

3. **Rate Limiting**:
   - General rules: 100 requests/minute
   - Endpoint-specific rules: Login (5/min), Register (3/min)

4. **CORS**:
   - Allowed origins: Frontend URLs
   - Allowed methods: GET, POST, PUT, DELETE, PATCH
   - Allowed headers: Authorization, Content-Type

5. **Health Checks**:
   - Service URLs for health endpoints
   - Check interval: 30 seconds

---

### Phase 2: Route Configuration

#### 2.1 Define Service Routes
**Pattern**: `/api/{service}/{version}/{resource}`

**Examples**:
```
/api/identity/v1/auth/login          → IdentityService
/api/investors/v1/profiles           → InvestorProfileService
/api/ekyc/v1/submissions             → EkycService
/api/compliance/v1/checks            → ComplianceService
/api/fund-balance/v1/balances        → FundBalanceService
/api/payments/v1/transactions        → PaymentService
/api/notifications/v1/send           → NotificationService
```

#### 2.2 Configure YARP Routes & Clusters
**In appsettings.json**:

**Routes**:
- Route priority (authentication endpoints first)
- Path matching patterns
- Authorization policies
- Rate limit rules per route

**Clusters**:
- Service discovery (static for now, K8s later)
- Health check URLs
- Load balancing: RoundRobin
- Session affinity (if needed)

---

### Phase 3: Authentication & Authorization

#### 3.1 JWT Authentication Setup
**Integration with IdentityService**:

1. Configure JWT Bearer authentication:
   - Authority: IdentityService OpenID configuration endpoint
   - Validate issuer, audience, lifetime
   - Cache public keys for token validation

2. Create authentication policies:
   - `RequireAuthenticated`: All protected routes
   - `AdminOnly`: Administrative endpoints
   - `InvestorOnly`: Investor-facing endpoints

#### 3.2 Authentication Filter
**File**: `Filters/YarpAuthenticationFilter.cs`

**Responsibilities**:
- Extract JWT from Authorization header
- Validate token signature & claims
- Attach user context to request
- Handle authentication failures (401)

#### 3.3 Token Forwarding
**Configuration**:
- Forward `Authorization` header to backend services
- Add gateway metadata headers:
  - `X-Gateway-Request-Id`: Correlation ID
  - `X-Forwarded-For`: Original client IP
  - `X-User-Id`: Authenticated user ID

---

### Phase 4: Rate Limiting

#### 4.1 Install AspNetCoreRateLimit
**Package**: `AspNetCoreRateLimit`

#### 4.2 Configure Rate Limit Rules
**Global rules**:
- 100 requests/minute per client IP
- 1000 requests/hour per client IP

**Endpoint-specific rules**:
```json
{
  "Endpoint": "*:/api/identity/v1/auth/login",
  "Period": "1m",
  "Limit": 5
}
```

#### 4.3 Rate Limit Storage
**Options**:
- In-memory (for single gateway instance)
- Redis (for multi-instance gateway with shared state)

**Implementation**: Use Redis for production scalability

---

### Phase 5: Observability

#### 5.1 Structured Logging (Serilog)
**Configuration**:

1. Log to:
   - Console (for development)
   - File (logs/gateway-.log for production)
   - Elasticsearch (future integration)

2. Log enrichment:
   - Request ID (correlation)
   - User ID (if authenticated)
   - Service name (destination)
   - Latency (response time)

3. Log levels:
   - Information: Successful requests
   - Warning: Rate limit exceeded
   - Error: Backend service failures

#### 5.2 Distributed Tracing (OpenTelemetry)
**Integration**:

1. Trace sources:
   - ASP.NET Core requests
   - HTTP client calls to backend services
   - Custom activities (authentication, rate limiting)

2. Exporters:
   - Console (development)
   - Jaeger (production)

3. Trace data:
   - Span: Gateway → IdentityService (authentication)
   - Span: Gateway → InvestorProfileService (business request)
   - Parent-child relationships

#### 5.3 Health Checks
**File**: `HealthChecks/ServiceHealthCheck.cs`

**Monitored services**:
- IdentityService: `https://localhost:44367/health-status`
- InvestorProfileService: `https://localhost:44366/health-status`
- EkycService: `https://localhost:44368/health-status`
- PostgreSQL: Connection check
- RabbitMQ: Connection check

**Health endpoint**: `/health`
**UI endpoint**: `/healthchecks-ui` (optional)

---

### Phase 6: Advanced Features

#### 6.1 Request/Response Transformation
**Use cases**:
1. Add standard headers to all requests:
   - `X-Gateway-Version: 1.0`
   - `X-Request-Timestamp: {timestamp}`

2. Strip sensitive headers from responses:
   - `X-Internal-Debug`

3. Rewrite paths:
   - `/api/investors/v1/profiles` → `/api/investors` (backend path)

#### 6.2 CORS Configuration
**Policy**:
- Allowed origins: Frontend URLs (configurable)
- Allowed methods: GET, POST, PUT, DELETE, PATCH
- Allowed headers: Authorization, Content-Type, X-Requested-With
- Expose headers: X-Total-Count (for pagination)
- Credentials: true (for cookie-based auth, if needed)

#### 6.3 API Versioning
**Strategy**: URL-based versioning (`/api/{service}/v1/...`)

**Future support**:
- Header-based versioning (`Api-Version: 1.0`)
- Deprecation warnings for old versions

---

### Phase 7: Error Handling

#### 7.1 Exception Handling Middleware
**File**: `Middleware/ExceptionHandlingMiddleware.cs`

**Handles**:
1. Backend service unavailable (503)
2. Gateway timeout (504)
3. Authentication failures (401)
4. Authorization failures (403)
5. Rate limit exceeded (429)

**Response format**:
```json
{
  "error": {
    "code": "SERVICE_UNAVAILABLE",
    "message": "The requested service is currently unavailable",
    "timestamp": "2026-01-11T12:00:00Z",
    "requestId": "abc-123-def-456"
  }
}
```

#### 7.2 Retry Policy (Polly)
**Configuration**:
- Retry transient failures (HTTP 5xx) up to 3 times
- Exponential backoff: 1s, 2s, 4s
- Circuit breaker: Open after 5 consecutive failures

---

### Phase 8: Security Hardening

#### 8.1 HTTPS Enforcement
- Redirect HTTP → HTTPS
- HSTS headers (Strict-Transport-Security)

#### 8.2 Security Headers
- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `X-XSS-Protection: 1; mode=block`
- `Content-Security-Policy: default-src 'self'`

#### 8.3 IP Whitelisting (Optional)
- Restrict admin endpoints to internal IPs
- Configurable whitelist in appsettings.json

#### 8.4 API Key Support (Future)
- For third-party integrations
- Separate from JWT for service-to-service auth

---

## Critical Files to Create/Modify

### New Files (Gateway Project)

1. **Program.cs**
   - YARP configuration
   - Authentication setup
   - Middleware registration
   - Health checks

2. **appsettings.json**
   - ReverseProxy routes & clusters
   - JWT authentication settings
   - Rate limit rules
   - CORS policy
   - Logging configuration

3. **appsettings.Development.json**
   - Development-specific settings (localhost URLs)

4. **appsettings.Production.json**
   - Production settings (Kubernetes service URLs)

5. **Middleware/RequestLoggingMiddleware.cs**
   - Log all incoming requests
   - Measure response time

6. **Middleware/ExceptionHandlingMiddleware.cs**
   - Global error handling
   - Standardized error responses

7. **Filters/YarpAuthenticationFilter.cs**
   - JWT validation
   - User context extraction

8. **HealthChecks/ServiceHealthCheck.cs**
   - Ping backend services
   - Report availability

9. **docker-compose.gateway.yml** (optional)
   - Containerized gateway
   - Integration with existing services

### Files to Modify (Backend Services)

#### IdentityService
- **appsettings.json**: Add ApiGateway as trusted audience
- **OpenIddictDataSeedContributor.cs**: Register gateway as client

#### InvestorProfileService, EkycService, etc.
- **appsettings.json**: Update JWT authentication to trust gateway tokens

---

## Configuration Examples

### YARP Routes Configuration (appsettings.json)

```json
{
  "ReverseProxy": {
    "Routes": {
      "identity-route": {
        "ClusterId": "identity-cluster",
        "Match": {
          "Path": "/api/identity/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/{**catch-all}" }
        ]
      },
      "investor-route": {
        "ClusterId": "investor-cluster",
        "Match": {
          "Path": "/api/investors/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/investors/{**catch-all}" }
        ],
        "AuthorizationPolicy": "RequireAuthenticated"
      },
      "ekyc-route": {
        "ClusterId": "ekyc-cluster",
        "Match": {
          "Path": "/api/ekyc/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/{**catch-all}" }
        ],
        "AuthorizationPolicy": "RequireAuthenticated"
      }
    },
    "Clusters": {
      "identity-cluster": {
        "Destinations": {
          "primary": {
            "Address": "https://localhost:44367"
          }
        },
        "HealthCheck": {
          "Active": {
            "Enabled": true,
            "Interval": "00:00:30",
            "Path": "/health-status"
          }
        }
      },
      "investor-cluster": {
        "Destinations": {
          "primary": {
            "Address": "https://localhost:44366"
          }
        },
        "HealthCheck": {
          "Active": {
            "Enabled": true,
            "Interval": "00:00:30",
            "Path": "/health-status"
          }
        }
      },
      "ekyc-cluster": {
        "Destinations": {
          "primary": {
            "Address": "https://localhost:44368"
          }
        },
        "HealthCheck": {
          "Active": {
            "Enabled": true,
            "Interval": "00:00:30",
            "Path": "/health-status"
          }
        }
      }
    }
  }
}
```

### JWT Authentication Configuration

```json
{
  "Authentication": {
    "JwtBearer": {
      "Authority": "https://localhost:44367",
      "Audience": "SFMS.ApiGateway",
      "RequireHttpsMetadata": true,
      "ValidateIssuer": true,
      "ValidateAudience": true,
      "ValidateLifetime": true,
      "ClockSkew": "00:05:00"
    }
  }
}
```

### Rate Limiting Configuration

```json
{
  "IpRateLimiting": {
    "EnableEndpointRateLimiting": true,
    "StackBlockedRequests": false,
    "RealIpHeader": "X-Real-IP",
    "ClientIdHeader": "X-ClientId",
    "HttpStatusCode": 429,
    "GeneralRules": [
      {
        "Endpoint": "*",
        "Period": "1m",
        "Limit": 100
      },
      {
        "Endpoint": "*",
        "Period": "1h",
        "Limit": 1000
      }
    ],
    "EndpointWhitelist": [
      "get:/health",
      "get:/health-status"
    ]
  }
}
```

---

## Testing & Verification

### Unit Tests
**Project**: `ApiGateway.Tests`

**Test cases**:
1. Route matching:
   - `/api/identity/v1/auth/login` → IdentityService
   - `/api/investors/v1/profiles` → InvestorProfileService

2. Authentication:
   - Valid JWT: Request forwarded
   - Invalid JWT: 401 Unauthorized
   - Missing JWT (public route): Request forwarded

3. Rate limiting:
   - Under limit: Request allowed
   - Exceeded limit: 429 Too Many Requests

### Integration Tests
**Test scenarios**:

1. **End-to-end authentication flow**:
   - Client → Gateway → IdentityService (login)
   - Gateway receives JWT
   - Client → Gateway → InvestorProfileService (with JWT)
   - Request forwarded with valid token

2. **Service health checks**:
   - All services up: Gateway /health returns 200
   - One service down: Gateway /health returns 503

3. **Rate limiting**:
   - Send 101 requests in 1 minute
   - 101st request returns 429

### Manual Testing
**Using curl/Postman**:

1. **Login via gateway**:
   ```bash
   curl -X POST https://localhost:5000/api/identity/v1/auth/login \
     -H "Content-Type: application/json" \
     -d '{"username":"admin","password":"1q2w3E*"}'
   ```

2. **Access protected resource**:
   ```bash
   curl https://localhost:5000/api/investors/v1/profiles \
     -H "Authorization: Bearer {token}"
   ```

3. **Check gateway health**:
   ```bash
   curl https://localhost:5000/health
   ```

---

## Deployment Strategy

### Development Environment
- Run gateway locally: `dotnet run --project ApiGateway`
- Access via: `https://localhost:5000`
- Backend services on their individual ports

### Docker Compose
**File**: `docker-compose.gateway.yml`

```yaml
services:
  gateway:
    image: sfms/api-gateway:latest
    build:
      context: ./gateway/ApiGateway
      dockerfile: Dockerfile
    ports:
      - "5000:80"
      - "5001:443"
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_URLS: "https://+:443;http://+:80"
    depends_on:
      - identity-service
      - investor-profile-service
    networks:
      - sfms-network
```

### Kubernetes
**Resources**:
- Deployment: 3 replicas for HA
- Service: LoadBalancer (external access)
- ConfigMap: appsettings.json
- Secret: JWT signing keys
- HPA: Auto-scale based on CPU/memory

---

## Performance Considerations

### Expected Load
- **Peak**: 1000 requests/second
- **Average**: 200 requests/second
- **Response time**: <100ms (gateway overhead)

### Optimizations
1. **Connection pooling**: Reuse HTTP connections to backend services
2. **Response caching**: Cache public endpoints (5-minute TTL)
3. **HTTP/2**: Enable for multiplexing
4. **Compression**: gzip/brotli for large responses

### Monitoring Metrics
- Requests/second (total, per service)
- Response time percentiles (P50, P95, P99)
- Error rate (4xx, 5xx)
- Backend service health

---

## Rollout Plan

### Phase 1: Gateway Setup (Week 1)
✅ Create YARP project
✅ Configure routes for existing services (Identity, InvestorProfile, Ekyc)
✅ Implement JWT authentication
✅ Add health checks

### Phase 2: Observability (Week 1)
✅ Integrate Serilog
✅ Add OpenTelemetry tracing
✅ Configure health check UI

### Phase 3: Security & Rate Limiting (Week 2)
✅ Implement rate limiting
✅ Add CORS configuration
✅ Security headers
✅ Error handling middleware

### Phase 4: Testing (Week 2)
✅ Unit tests
✅ Integration tests
✅ Load testing (JMeter/k6)

### Phase 5: Deployment (Week 3)
✅ Dockerize gateway
✅ Update docker-compose
✅ Kubernetes manifests
✅ Production rollout

---

## Success Criteria

### Functional
✅ All routes correctly forward to backend services
✅ JWT authentication enforced on protected routes
✅ Rate limiting prevents abuse
✅ Health checks report service availability
✅ CORS allows frontend access

### Performance
✅ Gateway overhead <50ms (P95)
✅ Handles 1000 req/s without degradation
✅ No memory leaks under sustained load

### Observability
✅ All requests logged with correlation IDs
✅ Distributed traces visible in Jaeger
✅ Alerts triggered on service failures

### Security
✅ No unauthorized access to protected resources
✅ HTTPS enforced
✅ Security headers present
✅ Rate limits prevent DoS

---

## Risks & Mitigations

### Risk 1: Single Point of Failure
**Impact**: Gateway down = all services inaccessible
**Mitigation**: Deploy 3+ replicas with load balancer

### Risk 2: Gateway Becomes Bottleneck
**Impact**: Slow gateway delays all requests
**Mitigation**: Connection pooling, response caching, horizontal scaling

### Risk 3: Configuration Drift
**Impact**: Gateway routes out of sync with backend services
**Mitigation**: Automated config validation, service discovery (future)

### Risk 4: Security Vulnerabilities
**Impact**: Compromised gateway exposes all services
**Mitigation**: Regular security audits, dependency updates, penetration testing

---

## Future Enhancements

### Service Discovery
- Replace static cluster URLs with Consul/K8s service discovery
- Auto-register new services

### Advanced Load Balancing
- Weighted routing (A/B testing)
- Canary deployments
- Geo-based routing

### GraphQL Gateway
- Federated GraphQL layer over REST services
- Single query across multiple services

### WebSocket Support
- Real-time notifications via WebSocket
- Gateway as WebSocket proxy

### API Analytics
- Request volume dashboards
- User behavior analytics
- Cost attribution (per service/tenant)

---

## Documentation Requirements

### Developer Documentation
1. **Gateway Architecture Guide**: How YARP works, routing logic
2. **Adding New Routes**: Step-by-step for new services
3. **Local Development Setup**: Run gateway with backend services

### Operations Documentation
1. **Deployment Guide**: Docker, Kubernetes procedures
2. **Troubleshooting**: Common issues, log analysis
3. **Monitoring Runbook**: Alerts, response procedures

### API Documentation
1. **External API Specification**: OpenAPI/Swagger for public routes
2. **Authentication Guide**: How to obtain and use JWTs
3. **Rate Limits**: Per-endpoint limits, quotas

---

## Conclusion

This implementation plan provides a comprehensive roadmap for building a production-ready YARP API Gateway for the SFMS InvestorManagement module. The gateway will:

✅ Centralize all external access
✅ Enforce authentication & authorization
✅ Protect services with rate limiting
✅ Enable observability with logging & tracing
✅ Scale horizontally for high availability

**Estimated Effort**: 3 weeks (1 developer)
**Priority**: High (critical infrastructure)
**Dependencies**: IdentityService must be running for JWT validation

Once implemented, the gateway will serve as the foundation for all client interactions, enabling secure, scalable, and observable microservices architecture.
