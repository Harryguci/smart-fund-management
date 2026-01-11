# IdentityService Quick Start Guide

## Prerequisites

Ensure infrastructure services are running:
```bash
cd e:\final_project\SmartFund\modules\InvestorManagement
docker-compose ps
```

You should see:
- ✅ sfms-postgres (healthy)
- ✅ sfms-rabbitmq (healthy)
- ✅ sfms-redis (healthy)

If not running:
```bash
docker-compose up -d
```

---

## Running the Service

### Option 1: Using dotnet run

```bash
cd e:\final_project\SmartFund\modules\InvestorManagement\services\IdentityService
dotnet run --project src/IdentityService.HttpApi.Host
```

### Option 2: Using Visual Studio / VS Code

1. Open `IdentityService.slnx` in your IDE
2. Set `IdentityService.HttpApi.Host` as startup project
3. Press F5 or click Run

---

## Access Points

Once running:

- **Swagger UI**: https://localhost:44367/swagger
- **Health Check**: https://localhost:44367/health-status
- **OpenID Configuration**: https://localhost:44367/.well-known/openid-configuration

---

## Testing Authentication

### 1. Get Access Token

Using the default admin user:

```bash
curl -k -X POST https://localhost:44367/connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=password&client_id=IdentityService_App&username=admin&password=1q2w3E*&scope=IdentityService"
```

**Response:**
```json
{
  "access_token": "eyJhbGc...",
  "token_type": "Bearer",
  "expires_in": 3600,
  "refresh_token": "eyJhbGc..."
}
```

### 2. List Users

```bash
curl -k -X GET https://localhost:44367/api/identity/users \
  -H "Authorization: Bearer {access_token}"
```

### 3. Get Current User Profile

```bash
curl -k -X GET https://localhost:44367/api/account/my-profile \
  -H "Authorization: Bearer {access_token}"
```

---

## Default Credentials

**Admin User:**
- Username: `admin`
- Email: `admin@abp.io`
- Password: `1q2w3E*`

⚠️ **Change this password in production!**

---

## Common Operations

### Create a New User

```bash
curl -k -X POST https://localhost:44367/api/identity/users \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {access_token}" \
  -d '{
    "userName": "investor1",
    "email": "investor1@example.com",
    "password": "Pass@123",
    "name": "John Doe",
    "surname": "Investor",
    "phoneNumber": "+1234567890",
    "isActive": true,
    "lockoutEnabled": false,
    "roleNames": ["investor"]
  }'
```

### Create a New Role

```bash
curl -k -X POST https://localhost:44367/api/identity/roles \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {access_token}" \
  -d '{
    "name": "investor",
    "isDefault": false,
    "isPublic": true
  }'
```

### Assign Role to User

```bash
curl -k -X PUT https://localhost:44367/api/identity/users/{userId}/roles \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {access_token}" \
  -d '{
    "roleNames": ["investor", "user"]
  }'
```

---

## Database Management

### Run Migrations

```bash
cd src/IdentityService.DbMigrator
dotnet run
```

### Connect to Database

```bash
docker exec -it sfms-postgres psql -U sfms -d sfms_identity
```

**Useful SQL Commands:**
```sql
-- List all tables
\dt

-- Count users
SELECT COUNT(*) FROM identity."AbpUsers";

-- View roles
SELECT * FROM identity."AbpRoles";

-- View user roles
SELECT u."UserName", r."Name"
FROM identity."AbpUsers" u
JOIN identity."AbpUserRoles" ur ON u."Id" = ur."UserId"
JOIN identity."AbpRoles" r ON ur."RoleId" = r."Id";
```

---

## RabbitMQ Verification

### Check Connection

1. Open RabbitMQ Management UI: http://localhost:15672
2. Login: `sfms` / `changeme_rabbit`
3. Go to **Connections** tab
4. Look for "IdentityService" connection

### Check Exchange

1. Go to **Exchanges** tab
2. Find `SFMS.InvestorManagement`
3. Check bindings and queues

---

## Troubleshooting

### Port Already in Use

If you see:
```
Unable to bind to https://localhost:44367
```

**Solution:** Change port in these files:
- `src/IdentityService.HttpApi.Host/appsettings.json`
- `src/IdentityService.HttpApi.Host/Properties/launchSettings.json`
- `src/IdentityService.DbMigrator/appsettings.json`

### Database Connection Failed

**Check if PostgreSQL is running:**
```bash
docker ps | grep postgres
```

**Restart PostgreSQL:**
```bash
docker-compose restart postgres
```

### RabbitMQ Connection Failed

**Check if RabbitMQ is running:**
```bash
docker ps | grep rabbitmq
```

**View RabbitMQ logs:**
```bash
docker logs sfms-rabbitmq
```

### Cannot Get Access Token

**Common issues:**
1. Check username/password are correct
2. Ensure `client_id` is correct: `IdentityService_App`
3. Verify database is seeded (run DbMigrator)
4. Check HTTPS certificate is trusted

---

## API Documentation

All API endpoints are documented in Swagger UI:

**Access:** https://localhost:44367/swagger

**Main API Groups:**
- `/api/account` - Account management (register, login, profile)
- `/api/identity/users` - User CRUD operations
- `/api/identity/roles` - Role management
- `/api/identity/organization-units` - Organizational structure
- `/api/permission-management` - Permission assignments
- `/api/feature-management` - Feature flags
- `/api/multi-tenancy/tenants` - Tenant management
- `/connect/token` - OAuth token endpoint
- `/connect/authorize` - OAuth authorization endpoint

---

## Development Tips

### Enable Detailed Logging

Edit `appsettings.json`:
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Information",
        "System": "Warning"
      }
    }
  }
}
```

### Disable HTTPS in Development

⚠️ **Not recommended** but if needed:

In `Program.cs`:
```csharp
app.UseHttpsRedirection(); // Comment this line
```

In `appsettings.json`:
```json
{
  "AuthServer": {
    "RequireHttpsMetadata": false  // Change to false
  }
}
```

---

## Integration with Other Services

### Configure Other Services to Use IdentityService

In your other services (e.g., InvestorProfileService), add to `appsettings.json`:

```json
{
  "AuthServer": {
    "Authority": "https://localhost:44367",
    "RequireHttpsMetadata": true,
    "SwaggerClientId": "YourService_Swagger"
  }
}
```

And in their `Startup.cs` or `Program.cs`:
```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = configuration["AuthServer:Authority"];
        options.RequireHttpsMetadata = Convert.ToBoolean(configuration["AuthServer:RequireHttpsMetadata"]);
        options.Audience = "IdentityService";
    });
```

---

## Production Deployment

### Environment Variables

Set these in production:

```bash
export ConnectionStrings__Default="Host=prod-db;Port=5432;Database=sfms_identity;User ID=sfms;Password=<strong-password>"
export AuthServer__CertificatePassPhrase="<strong-passphrase>"
export StringEncryption__DefaultPassPhrase="<strong-passphrase>"
export RabbitMQ__Connections__Default__Password="<rabbitmq-password>"
```

### Change Default Admin Password

```bash
curl -X POST https://your-domain/api/account/change-password \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {access_token}" \
  -d '{
    "currentPassword": "1q2w3E*",
    "newPassword": "NewStrongPassword@2026"
  }'
```

### Enable Production Logging

Configure Serilog to write to:
- File system
- Elasticsearch
- Seq
- Application Insights

---

## Next Steps

1. ✅ Service is running - proceed to test authentication flows
2. Create custom roles for your application (investor, fund-manager, admin)
3. Configure external login providers (Google, Facebook)
4. Set up 2FA for sensitive accounts
5. Integrate with other SFMS services
6. Set up monitoring and alerting

---

## Support

For issues or questions:
- Check [IMPLEMENTATION_SUMMARY.md](./IMPLEMENTATION_SUMMARY.md) for detailed documentation
- Review [SERVICE_DEVELOPMENT_GUIDE.md](../../docs/technical/SERVICE_DEVELOPMENT_GUIDE.md)
- Check ABP Framework documentation: https://abp.io/docs/latest

---

**Version**: 1.0
**Last Updated**: January 11, 2026
**Status**: Production Ready ✅
