# API Versioning Guide - SFMS API Gateway

## Overview

The SFMS API Gateway implements **URL-based versioning** to support backward compatibility and smooth API evolution across all microservices in the InvestorManagement module.

**Last Updated**: January 12, 2026

---

## Versioning Strategy

### URL Pattern

All API endpoints follow this pattern:

```
/api/{service}/{version}/{resource}
```

**Components**:
- `service`: Service identifier (e.g., `identity`, `investors`, `ekyc`)
- `version`: API version (e.g., `v1`, `v2`, `v3`)
- `resource`: Specific resource endpoint (e.g., `auth/login`, `profiles`)

### Examples

| Service | Versioned URL | Backend URL |
|---------|---------------|-------------|
| Identity Service | `/api/identity/v1/auth/login` | `https://localhost:44367/api/auth/login` |
| Investor Profile | `/api/investors/v1/profiles` | `https://localhost:44366/api/investors/profiles` |
| eKYC Service | `/api/ekyc/v1/submissions` | `https://localhost:44368/api/submissions` |
| Compliance | `/api/compliance/v1/checks` | `https://localhost:44369/api/checks` |
| Audit Service | `/api/audit/v1/logs` | `https://localhost:44370/api/logs` |
| Fund Balance | `/api/fund-balance/v1/balances` | `https://localhost:44371/api/balances` |
| Payment Service | `/api/payments/v1/transactions` | `https://localhost:44372/api/transactions` |
| Notifications | `/api/notifications/v1/send` | `https://localhost:44373/api/send` |

---

## Supported Routes

### Version 1 (v1) - Current Stable

All services support the `v1` API version:

#### Identity Service
```
POST   /api/identity/v1/auth/login          - User authentication
POST   /api/identity/v1/auth/register       - User registration
POST   /api/identity/v1/auth/refresh        - Refresh token
GET    /api/identity/v1/users/{id}          - Get user details
```

#### Investor Profile Service
```
GET    /api/investors/v1/profiles           - List investor profiles
GET    /api/investors/v1/profiles/{id}      - Get investor profile
POST   /api/investors/v1/profiles           - Create investor profile
PUT    /api/investors/v1/profiles/{id}      - Update investor profile
DELETE /api/investors/v1/profiles/{id}      - Delete investor profile
```

#### eKYC Service
```
POST   /api/ekyc/v1/submissions             - Submit KYC documents
GET    /api/ekyc/v1/submissions/{id}        - Get KYC submission status
PUT    /api/ekyc/v1/submissions/{id}/verify - Verify KYC submission
```

#### Compliance Service
```
POST   /api/compliance/v1/checks            - Run compliance check
GET    /api/compliance/v1/checks/{id}       - Get compliance check result
GET    /api/compliance/v1/reports           - List compliance reports
```

#### Audit Service (Admin Only)
```
GET    /api/audit/v1/logs                   - List audit logs
GET    /api/audit/v1/logs/{id}              - Get specific audit log
POST   /api/audit/v1/logs/search            - Search audit logs
```

#### Fund Balance Service
```
GET    /api/fund-balance/v1/balances        - Get fund balances
GET    /api/fund-balance/v1/balances/{id}   - Get specific balance
POST   /api/fund-balance/v1/calculate       - Calculate balance
```

#### Payment Service
```
POST   /api/payments/v1/transactions        - Create payment transaction
GET    /api/payments/v1/transactions/{id}   - Get transaction details
GET    /api/payments/v1/transactions        - List transactions
```

#### Notification Service
```
POST   /api/notifications/v1/send           - Send notification
GET    /api/notifications/v1/{id}           - Get notification status
GET    /api/notifications/v1/templates      - List notification templates
```

---

## Legacy Routes (Non-Versioned)

For backward compatibility, the gateway also supports **legacy routes** without version numbers:

```
/api/{service}/{resource}
```

### Deprecation Warnings

Legacy routes return special headers to indicate deprecation:

```http
HTTP/1.1 200 OK
X-API-Version: legacy
X-API-Deprecated: true
Content-Type: application/json
```

### Legacy Route Examples

```
POST /api/identity/auth/login       → Maps to /api/identity/v1/auth/login
GET  /api/investors/profiles         → Maps to /api/investors/v1/profiles
POST /api/ekyc/submissions           → Maps to /api/ekyc/v1/submissions
```

**Recommendation**: All clients should migrate to versioned routes (`/v1/`) as legacy support may be removed in future releases.

---

## Authentication & Authorization

### By Version

| Version | Authentication | Authorization Policies |
|---------|----------------|------------------------|
| v1      | JWT Bearer     | RequireAuthenticated, AdminOnly, InvestorOnly |
| Legacy  | JWT Bearer     | Same as v1 |

### Protected Routes

Most routes require authentication except:
- `/api/identity/v1/auth/login` - Public
- `/api/identity/v1/auth/register` - Public
- `/health` - Public
- `/health-status` - Public

### Admin-Only Routes

The following routes require the `AdminOnly` policy:
- `/api/audit/v1/**` - All audit service endpoints

---

## Rate Limiting

### General Limits

| Period | Limit | Applies To |
|--------|-------|------------|
| 1 minute | 100 requests | All endpoints |
| 1 hour | 1000 requests | All endpoints |

### Endpoint-Specific Limits

| Endpoint | Period | Limit | Reason |
|----------|--------|-------|--------|
| `/api/identity/v1/auth/login` | 1 minute | 5 requests | Prevent brute force |
| `/api/identity/auth/login` (legacy) | 1 minute | 5 requests | Prevent brute force |
| `/api/identity/v1/auth/register` | 1 minute | 3 requests | Prevent spam |
| `/api/identity/auth/register` (legacy) | 1 minute | 3 requests | Prevent spam |

### Rate Limit Response

When rate limit is exceeded:

```http
HTTP/1.1 429 Too Many Requests
Retry-After: 60
Content-Type: application/json

{
  "error": "Rate limit exceeded. Please try again later."
}
```

---

## Client Migration Guide

### Step 1: Update API Base URL

**Before (Direct Service Access)**:
```javascript
const API_BASE = 'https://localhost:44367';
const response = await fetch(`${API_BASE}/api/auth/login`, { ... });
```

**After (Gateway with Versioning)**:
```javascript
const API_BASE = 'https://localhost:5000';
const response = await fetch(`${API_BASE}/api/identity/v1/auth/login`, { ... });
```

### Step 2: Update All Endpoint Paths

| Old Path (Direct) | New Path (Gateway) |
|-------------------|--------------------|
| `/api/auth/login` | `/api/identity/v1/auth/login` |
| `/api/investors` | `/api/investors/v1/profiles` |
| `/api/submissions` | `/api/ekyc/v1/submissions` |

### Step 3: Handle Version Headers (Optional)

Check for deprecation warnings in responses:

```javascript
const response = await fetch(url);

if (response.headers.get('X-API-Deprecated') === 'true') {
  console.warn('This endpoint is deprecated. Please update to the versioned URL.');
  const newVersion = response.headers.get('X-API-Version');
  console.warn(`Current version: ${newVersion}`);
}
```

### Step 4: Test All Endpoints

Run integration tests against the gateway:

```bash
# Test login
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'

# Test protected endpoint (requires token)
curl https://localhost:5000/api/investors/v1/profiles \
  -H "Authorization: Bearer {token}"
```

---

## Future Versions

### Version 2 (v2) - Planned

When introducing breaking changes, we'll add v2 routes:

```
/api/identity/v2/auth/login          - New authentication flow
/api/investors/v2/profiles           - Enhanced profile structure
```

### Version Lifecycle

| Status | Description | Support Duration |
|--------|-------------|------------------|
| **Current** (v1) | Fully supported | Indefinite |
| **Legacy** (non-versioned) | Deprecated but functional | 6-12 months |
| **Preview** (v2-beta) | Beta testing | N/A |
| **Sunset** | No longer supported | N/A |

### Deprecation Process

1. **Announce Deprecation**: 3 months before sunset
2. **Add Deprecation Headers**: Immediately
3. **Send Email Notifications**: To registered API consumers
4. **Final Removal**: After deprecation period

---

## Configuration Reference

### YARP Route Configuration

Each service has two routes configured in [appsettings.json](ApiGateway/appsettings.json):

1. **Versioned Route** (e.g., `identity-v1-route`)
   - Path: `/api/identity/v1/{**catch-all}`
   - No deprecation headers

2. **Legacy Route** (e.g., `identity-legacy-route`)
   - Path: `/api/identity/{**catch-all}`
   - Adds deprecation headers

### Example Route Configuration

```json
{
  "ReverseProxy": {
    "Routes": {
      "identity-v1-route": {
        "ClusterId": "identity-cluster",
        "Match": {
          "Path": "/api/identity/v1/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/{**catch-all}" }
        ]
      },
      "identity-legacy-route": {
        "ClusterId": "identity-cluster",
        "Match": {
          "Path": "/api/identity/{**catch-all}"
        },
        "Transforms": [
          { "PathPattern": "/api/{**catch-all}" },
          { "ResponseHeader": "X-API-Version", "Append": "legacy", "When": "Always" },
          { "ResponseHeader": "X-API-Deprecated", "Append": "true", "When": "Always" }
        ]
      }
    }
  }
}
```

---

## Testing Versioning

### Manual Testing

#### Test v1 Route:
```bash
curl -v https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"test","password":"test"}'
```

**Expected**: No deprecation headers

#### Test Legacy Route:
```bash
curl -v https://localhost:5000/api/identity/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"test","password":"test"}'
```

**Expected**: Includes headers:
```
X-API-Version: legacy
X-API-Deprecated: true
```

### Automated Testing

Create integration tests to verify:
1. ✅ v1 routes work correctly
2. ✅ Legacy routes still function
3. ✅ Legacy routes include deprecation headers
4. ✅ Both routes map to the same backend
5. ✅ Rate limits apply to both versioned and legacy routes

---

## API Documentation

### Swagger/OpenAPI

The gateway exposes Swagger documentation at:

```
https://localhost:5000/swagger
```

**Note**: Swagger shows both versioned and legacy routes. Clients should only use versioned routes for new integrations.

### Postman Collection

Import the Postman collection for easy testing:

```
modules/InvestorManagement/gateway/postman/SFMS-Gateway-API.postman_collection.json
```

---

## Best Practices

### For API Consumers

1. ✅ **Always use versioned routes** (`/v1/`, `/v2/`, etc.)
2. ✅ **Monitor deprecation headers** in responses
3. ✅ **Pin to specific version** in production
4. ✅ **Test new versions** in staging before upgrading
5. ✅ **Handle rate limits** gracefully with retry logic

### For Service Developers

1. ✅ **Maintain backward compatibility** within a version
2. ✅ **Use new version** for breaking changes
3. ✅ **Document all API changes** in release notes
4. ✅ **Test gateway integration** before deployment
5. ✅ **Update gateway config** when adding new endpoints

### For Gateway Administrators

1. ✅ **Monitor route usage** to identify legacy route consumers
2. ✅ **Notify consumers** before deprecating versions
3. ✅ **Keep clusters healthy** with active health checks
4. ✅ **Review rate limits** based on usage patterns
5. ✅ **Update documentation** with every version release

---

## Troubleshooting

### Issue: 404 Not Found on Versioned Route

**Cause**: Route not configured in gateway

**Solution**: Check [appsettings.json](ApiGateway/appsettings.json) for route definition

### Issue: Legacy Route Not Returning Deprecation Headers

**Cause**: Missing transform configuration

**Solution**: Verify `ResponseHeader` transforms in legacy route config

### Issue: Rate Limit Not Applied to Versioned Routes

**Cause**: Rate limit rules use wildcard patterns

**Solution**: Update `IpRateLimiting.GeneralRules` to include both versioned and legacy patterns

### Issue: Backend Service Returns 404

**Cause**: Path transformation incorrect

**Solution**: Check `PathPattern` transform - ensure it matches backend's expected path

---

## Security Considerations

### Version Enumeration

- ❌ **Don't expose** all available versions in error messages
- ✅ **Do return** 404 for unsupported versions
- ✅ **Do log** attempts to access unsupported versions

### Authorization by Version

- Different versions can have different authorization policies
- Example: v2 might require stronger authentication than v1

### Rate Limiting by Version

- Apply stricter limits to legacy versions to encourage migration
- Example: v1 = 100 req/min, legacy = 50 req/min

---

## Monitoring & Analytics

### Metrics to Track

1. **Version Usage Distribution**
   - % of requests per version
   - Identify when to sunset legacy versions

2. **Response Times by Version**
   - Compare performance across versions

3. **Error Rates by Version**
   - Detect issues with specific versions

4. **Rate Limit Hits by Version**
   - Understand usage patterns

### Dashboard Queries (Serilog/Elasticsearch)

```
# Count requests by version
RequestPath: "/api/*/v1/*" | stats count by ServiceName

# Legacy route usage
ResponseHeader: "X-API-Deprecated: true" | stats count by RequestPath
```

---

## Conclusion

The SFMS API Gateway versioning strategy provides:

✅ **Backward Compatibility**: Legacy routes continue to work
✅ **Clear Migration Path**: Deprecation headers guide consumers
✅ **Flexibility**: Easy to add new versions
✅ **Consistency**: Same pattern across all services
✅ **Observability**: Track version usage and migration progress

**Next Steps**:
1. Update client applications to use versioned routes
2. Monitor legacy route usage
3. Plan v2 API changes (if needed)
4. Document service-specific version differences

---

**References**:
- [API Gateway Plan](../docs/technical/API_gateway_plan.md)
- [Gateway Configuration](ApiGateway/appsettings.json)
- [Service Development Guide](../.claude/rules/SERVICE_DEVELOPMENT_GUIDE.md)
