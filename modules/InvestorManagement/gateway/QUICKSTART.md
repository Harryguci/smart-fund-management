# API Gateway Quick Start Guide

Get the SFMS API Gateway up and running in 5 minutes.

---

## Prerequisites

- ✅ .NET 10.0 SDK installed
- ✅ At least one backend service running (IdentityService recommended)
- ✅ Ports 5000 and 5001 available

---

## Quick Start

### 1. Navigate to Gateway Directory

```bash
cd modules/InvestorManagement/gateway/ApiGateway
```

### 2. Run the Gateway

```bash
dotnet run
```

### 3. Verify Gateway is Running

Open browser: **https://localhost:5000**

You should see:
```json
{
  "Service": "SFMS API Gateway",
  "Version": "1.0",
  "Status": "Running",
  "Timestamp": "2026-01-11T..."
}
```

### 4. Check Swagger UI

Open browser: **https://localhost:5000/swagger**

### 5. Check Health

```bash
curl https://localhost:5000/health
```

Expected response:
```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.123"
}
```

### 6. Check Backend Services Health

```bash
curl https://localhost:5000/health-status
```

---

## Testing Routes

### Example 1: Identity Service (Public Route)

```bash
curl -X POST https://localhost:5000/api/identity/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"1q2w3E*"}'
```

### Example 2: Investor Profile Service (Protected Route)

First, get a JWT token from login, then:

```bash
curl https://localhost:5000/api/investors/v1/profiles \
  -H "Authorization: Bearer YOUR_JWT_TOKEN_HERE"
```

---

## Common Issues

### Port Already in Use

**Error**: "Failed to bind to address https://localhost:5000"

**Solution**:
```bash
# Windows
netstat -ano | findstr :5000
taskkill /PID <PID> /F

# Linux/Mac
lsof -i :5000
kill -9 <PID>
```

### Backend Service Unavailable

**Error**: Health check shows services as unhealthy

**Solution**:
1. Verify backend services are running
2. Check ports in `appsettings.json` match your services
3. Check firewall settings

### JWT Authentication Fails

**Error**: 401 Unauthorized

**Solution**:
1. Verify IdentityService is running at `https://localhost:44367`
2. Check token expiration
3. Verify token is included in `Authorization: Bearer {token}` header

---

## Configuration

### Change Gateway Port

Edit `appsettings.json`:
```json
{
  "Urls": "https://localhost:YOUR_PORT;http://localhost:YOUR_HTTP_PORT"
}
```

### Add CORS Origin

Edit `appsettings.json`:
```json
{
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:3000",
      "https://your-frontend-url.com"
    ]
  }
}
```

### Disable HTTPS in Development

Edit `appsettings.Development.json`:
```json
{
  "Authentication": {
    "JwtBearer": {
      "RequireHttpsMetadata": false
    }
  }
}
```

---

## Logs

### View Logs

**Console**: Displayed in terminal

**File**: `logs/gateway-{date}.log`

```bash
# View latest logs
tail -f logs/gateway-$(date +%Y%m%d).log

# Windows
type logs\gateway-{current-date}.log
```

### Log Levels

- **Debug**: Detailed information (Development)
- **Information**: General information (Production)
- **Warning**: Potential issues
- **Error**: Errors and exceptions

---

## Swagger UI

Access: **https://localhost:5000/swagger**

- View all routes
- Test API endpoints
- See request/response schemas
- Try authentication

---

## Health Checks

### Gateway Health
**URL**: `/health`

**Response**:
```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.123"
}
```

### Backend Services Health
**URL**: `/health-status`

**Response**:
```json
{
  "status": "Degraded",
  "totalDuration": "00:00:01.234",
  "entries": {
    "Backend Services": {
      "status": "Degraded",
      "data": {
        "healthy_services": ["identity-cluster", "investor-profile-cluster"],
        "unhealthy_services": {
          "ekyc-cluster": "Connection refused"
        }
      }
    }
  }
}
```

---

## Rate Limiting

**Default Limits**:
- General: 100 requests/minute per IP
- Login: 5 requests/minute
- Register: 3 requests/minute

**Whitelisted**:
- `/health`
- `/health-status`
- `/swagger/*`

**When Exceeded**:
- Status: 429 Too Many Requests
- Wait: 1 minute

---

## Development Workflow

### 1. Start Backend Services

```bash
# IdentityService
cd modules/InvestorManagement/services/IdentityService/src/IdentityService.Web
dotnet run

# InvestorProfileService
cd modules/InvestorManagement/services/InvestorProfileService/src/InvestorProfileService.Web
dotnet run
```

### 2. Start Gateway

```bash
cd modules/InvestorManagement/gateway/ApiGateway
dotnet run
```

### 3. Test via Gateway

```bash
# Instead of: https://localhost:44367/api/identity/...
# Use: https://localhost:5000/api/identity/...
```

---

## Docker Quick Start

### Build Image

```bash
docker build -t sfms/api-gateway:latest .
```

### Run Container

```bash
docker run -d \
  --name sfms-gateway \
  -p 5000:80 \
  -p 5001:443 \
  -e ASPNETCORE_ENVIRONMENT=Development \
  sfms/api-gateway:latest
```

### View Logs

```bash
docker logs -f sfms-gateway
```

### Stop Container

```bash
docker stop sfms-gateway
docker rm sfms-gateway
```

---

## Useful Commands

### Build Project
```bash
dotnet build
```

### Run Project
```bash
dotnet run
```

### Run with Specific Environment
```bash
dotnet run --environment Production
```

### Restore Packages
```bash
dotnet restore
```

### Clean Build
```bash
dotnet clean
dotnet build
```

---

## Testing with curl

### Get Gateway Info
```bash
curl https://localhost:5000/
```

### Check Health
```bash
curl https://localhost:5000/health
```

### Test Rate Limiting
```bash
# Send 101 requests in quick succession
for i in {1..101}; do
  curl https://localhost:5000/health
done
# Request 101 should return 429
```

### Test Authentication
```bash
# Should fail (401 Unauthorized)
curl https://localhost:5000/api/investors/v1/profiles

# Should succeed (with valid token)
curl https://localhost:5000/api/investors/v1/profiles \
  -H "Authorization: Bearer YOUR_TOKEN"
```

---

## Next Steps

1. ✅ Gateway is running
2. ⏳ Start your backend services
3. ⏳ Test routes via gateway
4. ⏳ Integrate with frontend application
5. ⏳ Monitor logs and health checks

---

## Support

- **Documentation**: [README.md](ApiGateway/README.md)
- **Implementation Plan**: [API_gateway_plan.md](../docs/technical/API_gateway_plan.md)
- **Phase 1 Completion**: [PHASE1_COMPLETED.md](PHASE1_COMPLETED.md)

---

**Happy Coding!** 🚀
