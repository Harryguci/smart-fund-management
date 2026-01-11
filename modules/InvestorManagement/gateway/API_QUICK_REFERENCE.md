# API Gateway Quick Reference

**Quick reference for developers using the SFMS API Gateway**

---

## Gateway Endpoints

**Gateway URL**: `https://localhost:5000` (Development)

---

## Service Routes (Versioned - Recommended)

### Identity Service (Public)
```
POST   /api/identity/v1/auth/login          - Login
POST   /api/identity/v1/auth/register       - Register
POST   /api/identity/v1/auth/refresh        - Refresh token
GET    /api/identity/v1/users/{id}          - Get user
```

### Investor Profile Service (Auth Required)
```
GET    /api/investors/v1/profiles           - List profiles
GET    /api/investors/v1/profiles/{id}      - Get profile
POST   /api/investors/v1/profiles           - Create profile
PUT    /api/investors/v1/profiles/{id}      - Update profile
DELETE /api/investors/v1/profiles/{id}      - Delete profile
```

### eKYC Service (Auth Required)
```
POST   /api/ekyc/v1/submissions             - Submit KYC
GET    /api/ekyc/v1/submissions/{id}        - Get submission
PUT    /api/ekyc/v1/submissions/{id}/verify - Verify KYC
```

### Compliance Service (Auth Required)
```
POST   /api/compliance/v1/checks            - Run check
GET    /api/compliance/v1/checks/{id}       - Get result
```

### Audit Service (Admin Only)
```
GET    /api/audit/v1/logs                   - List logs
GET    /api/audit/v1/logs/{id}              - Get log
```

### Fund Balance Service (Auth Required)
```
GET    /api/fund-balance/v1/balances        - Get balances
POST   /api/fund-balance/v1/calculate       - Calculate
```

### Payment Service (Auth Required)
```
POST   /api/payments/v1/transactions        - Create transaction
GET    /api/payments/v1/transactions/{id}   - Get transaction
```

### Notification Service (Auth Required)
```
POST   /api/notifications/v1/send           - Send notification
GET    /api/notifications/v1/{id}           - Get status
```

---

## Rate Limits

| Endpoint | Limit |
|----------|-------|
| All endpoints | 100/min, 1000/hour |
| Login | 5/min |
| Register | 3/min |

**Rate limit exceeded**: `429 Too Many Requests`

---

## Authentication

### Get Token:
```bash
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'
```

### Use Token:
```bash
curl https://localhost:5000/api/investors/v1/profiles \
  -H "Authorization: Bearer {your-token}"
```

---

## JavaScript Examples

### Login:
```javascript
const response = await fetch('https://localhost:5000/api/identity/v1/auth/login', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ username: 'admin', password: '1q2w3E*' })
});
const { token } = await response.json();
```

### Call Protected Endpoint:
```javascript
const response = await fetch('https://localhost:5000/api/investors/v1/profiles', {
  headers: { 'Authorization': `Bearer ${token}` }
});
const profiles = await response.json();
```

---

## Common Response Codes

| Code | Meaning |
|------|---------|
| 200 | Success |
| 401 | Unauthorized - missing/invalid token |
| 403 | Forbidden - insufficient permissions |
| 404 | Not found |
| 429 | Rate limit exceeded |
| 500 | Server error |
| 503 | Service unavailable |

---

## Health Check

```bash
curl https://localhost:5000/health
```

---

## Legacy Routes (Deprecated)

Old routes without `/v1/` still work but include deprecation headers:

```
/api/identity/auth/login  → Use /api/identity/v1/auth/login instead
```

**Response includes**:
- `X-API-Version: legacy`
- `X-API-Deprecated: true`

---

## Need More Details?

See full documentation: [API_VERSIONING_GUIDE.md](API_VERSIONING_GUIDE.md)
