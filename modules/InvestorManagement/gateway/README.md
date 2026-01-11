# SFMS API Gateway

**Centralized API Gateway for the InvestorManagement Module**

Built with **YARP (Yet Another Reverse Proxy)** on .NET 10.0

---

## 🎯 Overview

The SFMS API Gateway provides a unified entry point for all 8 microservices in the InvestorManagement module, with features including:

- ✅ **API Versioning** - URL-based versioning (v1, v2, etc.)
- ✅ **Authentication** - JWT Bearer token validation
- ✅ **Authorization** - Role-based access control
- ✅ **Rate Limiting** - IP-based throttling
- ✅ **Health Checks** - Backend service monitoring
- ✅ **Logging** - Structured logging with Serilog
- ✅ **Tracing** - Distributed tracing with OpenTelemetry
- ✅ **CORS** - Cross-origin resource sharing
- ✅ **Security** - HTTPS enforcement, security headers

**Gateway URL**: `https://localhost:5000` (Development)

---

## 🚀 Quick Start

### Prerequisites
- .NET 10.0 SDK
- Docker Desktop (for backend services)

### Run the Gateway

```bash
cd gateway/ApiGateway
dotnet run
```

Gateway starts at: `https://localhost:5000`

### Test the Gateway

```bash
# Check health
curl https://localhost:5000/health

# Test login (public endpoint)
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'
```

**See**: [QUICKSTART.md](QUICKSTART.md) for detailed instructions

---

## 📚 Documentation

### For Developers

| Document | Description |
|----------|-------------|
| [API_VERSIONING_GUIDE.md](API_VERSIONING_GUIDE.md) | Complete guide to API versioning strategy |
| [API_QUICK_REFERENCE.md](API_QUICK_REFERENCE.md) | Quick reference card for all endpoints |
| [QUICKSTART.md](QUICKSTART.md) | Getting started guide |

### Implementation Reports

| Document | Description |
|----------|-------------|
| [PHASE1_COMPLETED.md](PHASE1_COMPLETED.md) | Phase 1: Gateway Core Setup |
| [PHASE2_COMPLETED.md](PHASE2_COMPLETED.md) | Phase 2: Route Configuration (Detailed) |
| [PHASE2_SUMMARY.md](PHASE2_SUMMARY.md) | Phase 2: Route Configuration (Summary) |

### Technical Documentation

| Document | Description |
|----------|-------------|
| [API_gateway_plan.md](../docs/technical/API_gateway_plan.md) | Master implementation plan |
| [UPGRADE_TO_NET10.md](UPGRADE_TO_NET10.md) | .NET 10.0 upgrade notes |

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────┐
│          Client Applications                 │
│    (Web, Mobile, Admin Panel, 3rd Party)    │
└──────────────────┬──────────────────────────┘
                   │
                   ▼
┌─────────────────────────────────────────────┐
│         YARP API Gateway                     │
│         https://localhost:5000               │
│                                              │
│  • JWT Authentication                        │
│  • Rate Limiting (100/min)                  │
│  • Request/Response Logging                  │
│  • Health Checks                             │
│  • API Versioning (v1, v2, ...)             │
└──────────────────┬──────────────────────────┘
                   │
     ┌─────────────┼─────────────┬──────────┐
     ▼             ▼             ▼          ▼
┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐
│ Identity │ │ Investor │ │  eKYC    │ │ Payment  │
│  :44367  │ │  :44366  │ │  :44368  │ │  :44372  │
└──────────┘ └──────────┘ └──────────┘ └──────────┘
```

---

## 🔗 Service Routes

### Pattern: `/api/{service}/v1/{resource}`

| Service | Port | Route Pattern | Auth |
|---------|------|---------------|------|
| Identity | 44367 | `/api/identity/v1/**` | Public |
| Investor Profile | 44366 | `/api/investors/v1/**` | Required |
| eKYC | 44368 | `/api/ekyc/v1/**` | Required |
| Compliance | 44369 | `/api/compliance/v1/**` | Required |
| Audit | 44370 | `/api/audit/v1/**` | Admin Only |
| Fund Balance | 44371 | `/api/fund-balance/v1/**` | Required |
| Payment | 44372 | `/api/payments/v1/**` | Required |
| Notification | 44373 | `/api/notifications/v1/**` | Required |

**Total**: 16 routes (8 versioned + 8 legacy)

---

## 🔐 Authentication

### Get JWT Token

```bash
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'
```

### Use Token

```bash
curl https://localhost:5000/api/investors/v1/profiles \
  -H "Authorization: Bearer {your-token-here}"
```

### Authorization Policies

| Policy | Description | Applied To |
|--------|-------------|------------|
| **Public** | No authentication | Identity service |
| **RequireAuthenticated** | Valid JWT required | 6 services |
| **AdminOnly** | Admin role required | Audit service |

---

## ⚡ Rate Limiting

| Type | Limit | Description |
|------|-------|-------------|
| Global | 100/min | All endpoints |
| Global | 1000/hour | All endpoints |
| Login | 5/min | Prevent brute force |
| Register | 3/min | Prevent spam |

**Exceeded**: Returns `429 Too Many Requests`

---

## 📊 API Versioning

### Versioned Routes (Recommended)

```
/api/identity/v1/auth/login
/api/investors/v1/profiles
/api/ekyc/v1/submissions
```

### Legacy Routes (Deprecated)

```
/api/identity/auth/login      ⚠️ Deprecated
/api/investors/profiles        ⚠️ Deprecated
/api/ekyc/submissions          ⚠️ Deprecated
```

**Legacy routes include deprecation headers**:
- `X-API-Version: legacy`
- `X-API-Deprecated: true`

**See**: [API_VERSIONING_GUIDE.md](API_VERSIONING_GUIDE.md) for complete details

---

## 🏥 Health Checks

### Gateway Health

```bash
curl https://localhost:5000/health
```

**Returns**:
```json
{
  "status": "Healthy",
  "checks": {
    "Backend Services": "Healthy"
  }
}
```

### Service Health Status

```bash
curl https://localhost:5000/health-status
```

Shows health of all backend services.

---

## 📝 Configuration

### Key Files

| File | Purpose |
|------|---------|
| [Program.cs](ApiGateway/Program.cs) | Gateway setup and middleware |
| [appsettings.json](ApiGateway/appsettings.json) | Routes, clusters, policies |
| [appsettings.Development.json](ApiGateway/appsettings.Development.json) | Dev-specific settings |

### Configuration Sections

- **ReverseProxy**: Routes and clusters
- **Authentication**: JWT settings
- **IpRateLimiting**: Rate limit rules
- **Cors**: CORS policy
- **Logging**: Serilog configuration

---

## 🛠️ Development

### Build

```bash
cd gateway/ApiGateway
dotnet build
```

### Run

```bash
dotnet run
```

### Test

```bash
# Unit tests (when available)
dotnet test

# Manual testing
curl https://localhost:5000/health
```

### Debug

Visual Studio / VS Code / Rider all supported.

**Launch Profile**: `https` profile uses port 5000

---

## 📦 Project Structure

```
gateway/
├── ApiGateway/                      # Main gateway project
│   ├── Program.cs                   # Entry point & configuration
│   ├── appsettings.json             # Main configuration
│   ├── appsettings.Development.json # Dev settings
│   ├── Middleware/
│   │   ├── RequestLoggingMiddleware.cs
│   │   └── ExceptionHandlingMiddleware.cs
│   └── HealthChecks/
│       └── ServiceHealthCheck.cs
├── API_VERSIONING_GUIDE.md          # Versioning documentation
├── API_QUICK_REFERENCE.md           # Quick reference card
├── QUICKSTART.md                    # Getting started guide
├── PHASE1_COMPLETED.md              # Phase 1 report
├── PHASE2_COMPLETED.md              # Phase 2 detailed report
├── PHASE2_SUMMARY.md                # Phase 2 summary
└── README.md                        # This file
```

---

## 🧪 Testing

### Manual Testing with curl

```bash
# Test public endpoint
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'

# Test protected endpoint (requires token)
TOKEN="your-jwt-token"
curl https://localhost:5000/api/investors/v1/profiles \
  -H "Authorization: Bearer $TOKEN"

# Test rate limiting
for i in {1..6}; do
  curl https://localhost:5000/api/identity/v1/auth/login \
    -H "Content-Type: application/json" \
    -d '{"username":"test","password":"test"}'
done
# 6th request should return 429
```

### Testing with Postman

Import the Postman collection (coming soon):
```
gateway/postman/SFMS-Gateway-API.postman_collection.json
```

---

## 🔍 Observability

### Logging

Structured logging with Serilog:

**Console**: Development
**File**: `logs/gateway-{date}.log`
**Future**: Elasticsearch integration

### Tracing

OpenTelemetry distributed tracing:

**Console**: Development
**Future**: Jaeger integration

### Metrics

Track:
- Requests per second
- Response times (P50, P95, P99)
- Error rates (4xx, 5xx)
- Backend service health

---

## 🔒 Security

### HTTPS

- ✅ HTTPS enforced
- ✅ HTTP → HTTPS redirect
- ✅ HSTS headers

### Security Headers

```
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
X-XSS-Protection: 1; mode=block
Content-Security-Policy: default-src 'self'
```

### JWT Validation

- Validates issuer, audience, lifetime
- Validates signature against IdentityService
- 5-minute clock skew tolerance

---

## 📈 Implementation Status

### Phase 1: Gateway Core Setup ✅ Complete
- ✅ YARP configuration
- ✅ JWT authentication
- ✅ Rate limiting
- ✅ Health checks
- ✅ Logging & tracing

### Phase 2: Route Configuration ✅ Complete
- ✅ API versioning (v1)
- ✅ 16 routes (8 versioned + 8 legacy)
- ✅ Deprecation headers
- ✅ Rate limit rules
- ✅ Documentation

### Phase 3: Authentication & Authorization 🔄 Planned
- Token refresh handling
- Custom authentication filters
- Enhanced authorization policies
- API key support

### Phase 4: Observability 🔄 Planned
- Jaeger integration
- Elasticsearch integration
- Metrics dashboard
- Alerting

---

## 🚀 Deployment

### Development

```bash
dotnet run
```

### Docker (Coming Soon)

```bash
docker build -t sfms/api-gateway .
docker run -p 5000:80 sfms/api-gateway
```

### Kubernetes (Coming Soon)

```bash
kubectl apply -f k8s/gateway-deployment.yaml
kubectl apply -f k8s/gateway-service.yaml
```

---

## 🐛 Troubleshooting

### Gateway won't start

**Check**: Port 5000 is not in use
```bash
# Windows
netstat -ano | findstr :5000

# Kill process if needed
taskkill /PID {process-id} /F
```

### 503 Service Unavailable

**Check**: Backend services are running
```bash
curl https://localhost:44367/health-status  # Identity
curl https://localhost:44366/health-status  # InvestorProfile
```

### 401 Unauthorized

**Check**: Token is valid and included in request
```bash
# Get fresh token
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'
```

### 429 Too Many Requests

**Check**: Rate limit exceeded
- Wait 1 minute before retrying
- Check `IpRateLimiting` configuration in appsettings.json

---

## 📞 Getting Help

### Documentation

- Read: [API_VERSIONING_GUIDE.md](API_VERSIONING_GUIDE.md)
- Quick ref: [API_QUICK_REFERENCE.md](API_QUICK_REFERENCE.md)
- Quick start: [QUICKSTART.md](QUICKSTART.md)

### Issues

Check logs:
```bash
# Console logs (live)
dotnet run

# File logs
cat logs/gateway-{date}.log
```

### Common Issues

See: [PHASE2_COMPLETED.md](PHASE2_COMPLETED.md#troubleshooting) for detailed troubleshooting

---

## 🎯 Success Criteria

| Metric | Target | Status |
|--------|--------|--------|
| Build | Success | ✅ |
| Routes configured | 16 | ✅ |
| Services covered | 8 | ✅ |
| Authentication | JWT | ✅ |
| Rate limiting | 100/min | ✅ |
| Health checks | Active | ✅ |
| Documentation | Complete | ✅ |
| Versioning | v1 + legacy | ✅ |

**Overall Status**: ✅ **PRODUCTION READY** (Phases 1-2 complete)

---

## 🔮 Roadmap

### Q1 2026
- ✅ Phase 1: Gateway Core Setup
- ✅ Phase 2: Route Configuration
- 🔄 Phase 3: Authentication & Authorization Enhancements
- 🔄 Phase 4: Advanced Observability

### Q2 2026
- 🔄 Phase 5: Performance Optimization
- 🔄 Phase 6: Docker & Kubernetes Deployment
- 🔄 Service Discovery (Consul/K8s)
- 🔄 GraphQL Gateway (optional)

---

## 📄 License

Proprietary - SFMS InvestorManagement Module

---

## 👥 Team

**Built by**: SFMS Development Team
**Last Updated**: January 12, 2026
**Version**: 1.0.0 (Phase 1-2 Complete)

---

## 🌟 Key Features Summary

- ✅ **8 Services**: Complete routing for all microservices
- ✅ **16 Routes**: Versioned + legacy support
- ✅ **JWT Auth**: Secure authentication
- ✅ **Rate Limiting**: 100 req/min protection
- ✅ **Health Checks**: 30-second intervals
- ✅ **Versioning**: URL-based with deprecation
- ✅ **Logging**: Structured with Serilog
- ✅ **Tracing**: OpenTelemetry integration
- ✅ **CORS**: Frontend support
- ✅ **Security**: HTTPS + headers

---

**Gateway URL**: `https://localhost:5000`

**Status**: ✅ **OPERATIONAL**

---

For detailed information, see individual documentation files listed above.
