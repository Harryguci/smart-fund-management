# IdentityService - Smart Fund Management System

## Overview
The IdentityService provides authentication, authorization, and identity management for the Smart Fund Management System (SFMS). Built on ABP Framework 10.0.1 with OpenIddict, it offers enterprise-grade security and OAuth 2.0 / OpenID Connect capabilities.

## Status
✅ **FULLY IMPLEMENTED & TESTED** (January 11, 2026)

---

## Quick Start

### Prerequisites
- .NET 10.0 SDK
- PostgreSQL 14 (via Docker)
- RabbitMQ 3.12 (via Docker)
- Redis 7 (optional, via Docker)

### Option 1: Run with Docker (recommended for local cluster)

From the `modules/InvestorManagement` directory:

```bash
# Start infra + IdentityService
docker-compose up -d postgres rabbitmq redis identity-service
```

Then start the API Gateway (from `modules/InvestorManagement/gateway/ApiGateway`):

```bash
dotnet run --environment Development
```

When running this way:
- Gateway calls IdentityService at `http://identity-service:8080` on the Docker network.
- IdentityService is exposed on your host at `https://localhost:44301` (mapped by Docker).

Build/publish image manually if needed:

```bash
cd modules/InvestorManagement/services/IdentityService
docker build -t sfms/identity-service:dev .
```

You can then access:
- **Swagger UI** via the gateway: `https://localhost:5000/swagger`
- **Identity endpoints** via gateway: `https://localhost:5000/api/identity/...`

### Start Infrastructure
```bash
cd e:\final_project\SmartFund\modules\InvestorManagement
docker-compose up -d postgres rabbitmq redis
```

### Run Database Migration
```bash
cd services/IdentityService/src/IdentityService.DbMigrator
dotnet run
```

### Start the Service
```bash
cd ../IdentityService.HttpApi.Host
dotnet run
```

### Access the Service
- **Swagger UI**: https://localhost:44367/swagger
- **Health Check**: https://localhost:44367/health-status
- **OpenID Config**: https://localhost:44367/.well-known/openid-configuration

### Default Admin Credentials
- **Username**: `admin`
- **Password**: `1q2w3E*`

⚠️ **Change this password before going to production!**

---

## Public registration (split flows)

Anonymous registration is exposed through the API gateway under `/api/public/registration/*` (rate-limited).

- **Investors** — `POST /api/public/registration/investor` (multipart): form field `metadata` (JSON matching `RegisterInvestorPublicDto`) and required file field `document`. Creates the user with the **Investor** role, calls InvestorProfileService internal APIs to create the profile and store the identity document, and rolls back the user if downstream steps fail. Requires matching `Registration:InternalApiKey` and `RemoteServices:InvestorProfile:BaseUrl` on IdentityService, and the same key on InvestorProfileService.
- **Specialists** — `POST /api/public/registration/specialist` (JSON body `RegisterSpecialistPublicDto`). Creates an **inactive** user and a pending `SpecialistRegistrationRequest`; the **FinanceSpecialist** role is assigned only after an admin approves via `POST /api/identity/admin/specialist-registrations/{id}/approve` (permission `SmartFund.Staffing.ApproveSpecialistRegistration`).

Legacy `POST /api/account/register` may remain for backward compatibility; the investor portal UI uses the new flows.

---

## Technology Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| Framework | ABP Framework | 10.0.1 |
| Runtime | .NET | 10.0 |
| Database | PostgreSQL | 14 |
| Event Bus | RabbitMQ | 3.12 |
| Cache | Redis | 7.0 |
| Auth Server | OpenIddict | Latest |
| API | REST + gRPC | - |

---

## Key Features

### Core Identity Features (via ABP Identity Module)
- ✅ User registration and authentication
- ✅ Role-based access control (RBAC)
- ✅ Claims-based authorization
- ✅ Permission management
- ✅ Organization units
- ✅ Two-factor authentication (2FA)
- ✅ External login providers (Google, Facebook, Microsoft)
- ✅ Password policies and validation
- ✅ Account lockout protection
- ✅ Session management
- ✅ Security event logging
- ✅ Comprehensive audit trails
- ✅ Multi-tenancy support

### OAuth 2.0 / OpenID Connect (via OpenIddict)
- ✅ JWT token issuance and validation
- ✅ Refresh token support
- ✅ Token revocation
- ✅ Client credentials flow
- ✅ Authorization code flow
- ✅ Resource owner password flow
- ✅ Token introspection
- ✅ Discovery endpoint

### Enterprise Features
- ✅ Multi-tenancy
- ✅ Feature management
- ✅ Setting management
- ✅ Audit logging
- ✅ Background jobs
- ✅ Distributed events (RabbitMQ)
- ✅ Health checks
- ✅ Swagger documentation

---

## Project Structure

```
IdentityService/
├── src/
│   ├── IdentityService.Domain.Shared/          # Enums, constants, shared DTOs
│   ├── IdentityService.Domain/                 # Domain entities, services
│   ├── IdentityService.Application.Contracts/  # Service interfaces, DTOs
│   ├── IdentityService.Application/            # Application services
│   ├── IdentityService.EntityFrameworkCore/    # EF Core, DbContext
│   ├── IdentityService.HttpApi/                # REST controllers
│   ├── IdentityService.HttpApi.Client/         # HTTP client library
│   ├── IdentityService.HttpApi.Host/           # Host application
│   └── IdentityService.DbMigrator/             # Database migration tool
└── test/
    ├── IdentityService.Domain.Tests/           # Domain unit tests
    ├── IdentityService.Application.Tests/      # Application tests
    ├── IdentityService.EntityFrameworkCore.Tests/
    └── IdentityService.HttpApi.Client.ConsoleTestApp/
```

---

## API Endpoints

### Account Management
```http
POST   /api/account/register              # Register new user
POST   /api/account/login                 # Login
POST   /api/account/logout                # Logout
POST   /api/account/send-password-reset-code
POST   /api/account/reset-password
POST   /api/account/verify-password-reset-token
GET    /api/account/my-profile            # Get current user profile
PUT    /api/account/my-profile            # Update profile
GET    /api/account/profile-picture/{id}
POST   /api/account/profile-picture
```

### User Management
```http
GET    /api/identity/users                # List all users
GET    /api/identity/users/{id}           # Get user by ID
POST   /api/identity/users                # Create user
PUT    /api/identity/users/{id}           # Update user
DELETE /api/identity/users/{id}           # Delete user
GET    /api/identity/users/{id}/roles     # Get user roles
PUT    /api/identity/users/{id}/roles     # Update user roles
GET    /api/identity/users/lookup         # User lookup
```

### Role Management
```http
GET    /api/identity/roles                # List roles
GET    /api/identity/roles/{id}           # Get role
POST   /api/identity/roles                # Create role
PUT    /api/identity/roles/{id}           # Update role
DELETE /api/identity/roles/{id}           # Delete role
```

### Claim Type Management
```http
GET    /api/identity/claim-types
POST   /api/identity/claim-types
PUT    /api/identity/claim-types/{id}
DELETE /api/identity/claim-types/{id}
```

### Organization Units
```http
GET    /api/identity/organization-units
POST   /api/identity/organization-units
PUT    /api/identity/organization-units/{id}
DELETE /api/identity/organization-units/{id}
GET    /api/identity/organization-units/{id}/members
POST   /api/identity/organization-units/{id}/members
DELETE /api/identity/organization-units/{id}/members/{memberId}
```

### OAuth 2.0 / OpenID Connect
```http
POST   /connect/token                     # Get access token
POST   /connect/authorize                 # Authorization
POST   /connect/introspect                # Token introspection
POST   /connect/revoke                    # Token revocation
GET    /.well-known/openid-configuration  # Discovery
GET    /.well-known/jwks                  # JSON Web Key Set
```

### Permission Management
```http
GET    /api/permission-management/permissions
PUT    /api/permission-management/permissions
```

### Feature Management
```http
GET    /api/feature-management/features
PUT    /api/feature-management/features
```

### Tenant Management
```http
GET    /api/multi-tenancy/tenants
GET    /api/multi-tenancy/tenants/{id}
POST   /api/multi-tenancy/tenants
PUT    /api/multi-tenancy/tenants/{id}
DELETE /api/multi-tenancy/tenants/{id}
GET    /api/multi-tenancy/tenants/by-name/{name}
```

---

## Configuration

### Database Connection
File: `appsettings.json`
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=sfms_identity;User ID=sfms;Password=changeme_postgres;"
  }
}
```

### Authentication Server
```json
{
  "AuthServer": {
    "Authority": "https://localhost:44367",
    "RequireHttpsMetadata": true,
    "SwaggerClientId": "IdentityService_Swagger",
    "CertificatePassPhrase": "71453060-8079-43f2-bf88-7f7c5a7d60d6"
  }
}
```

### RabbitMQ Event Bus
```json
{
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "localhost",
        "Port": "5672",
        "UserName": "sfms",
        "Password": "changeme_rabbit",
        "VirtualHost": "sfms"
      }
    },
    "EventBus": {
      "ClientName": "IdentityService",
      "ExchangeName": "SFMS.InvestorManagement"
    }
  }
}
```

---

## Database Schema

**Database**: `sfms_identity`
**Schema**: `identity`
**Tables**: 38 tables

### Core Identity Tables
- `AbpUsers` - User accounts
- `AbpRoles` - User roles
- `AbpUserRoles` - User-role mappings
- `AbpUserClaims` - Custom user claims
- `AbpRoleClaims` - Custom role claims
- `AbpUserLogins` - External login providers
- `AbpUserTokens` - User authentication tokens
- `AbpSecurityLogs` - Security events
- `AbpSessions` - User sessions
- `AbpLinkUsers` - Linked user accounts
- `AbpOrganizationUnits` - Organizational hierarchy
- `AbpUserOrganizationUnits` - User-org mappings

### OpenIddict Tables
- `OpenIddictApplications` - OAuth/OIDC clients
- `OpenIddictAuthorizations` - User authorizations
- `OpenIddictScopes` - OAuth scopes
- `OpenIddictTokens` - Access/refresh tokens

### Management Tables
- `AbpPermissionGrants` - Permission assignments
- `AbpPermissions` - Permission definitions
- `AbpSettings` - Application settings
- `AbpTenants` - Tenant data
- `AbpAuditLogs` - Audit trail
- `AbpAuditLogActions` - Detailed audit actions
- `AbpBackgroundJobs` - Job queue
- `AbpFeatureValues` - Feature flags
- `AbpClaimTypes` - Custom claim types

---

## Testing Examples

### Get Access Token
```bash
curl -k -X POST https://localhost:44367/connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=password" \
  -d "client_id=IdentityService_App" \
  -d "username=admin" \
  -d "password=1q2w3E*" \
  -d "scope=IdentityService"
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

### List Users
```bash
curl -k -X GET https://localhost:44367/api/identity/users \
  -H "Authorization: Bearer {access_token}"
```

### Create User
```bash
curl -k -X POST https://localhost:44367/api/identity/users \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {access_token}" \
  -d '{
    "userName": "investor1",
    "email": "investor1@example.com",
    "password": "Pass@123",
    "name": "John",
    "surname": "Doe",
    "phoneNumber": "+1234567890",
    "isActive": true,
    "lockoutEnabled": false,
    "roleNames": ["investor"]
  }'
```

### Create Role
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

---

## Security Features

### Authentication
- Password-based authentication with PBKDF2 hashing
- JWT bearer token authentication
- OAuth 2.0 / OpenID Connect flows
- Two-factor authentication (2FA)
- External login providers (configurable)
- Refresh token rotation

### Authorization
- Role-based access control (RBAC)
- Claims-based authorization
- Permission-based authorization
- Organization unit-based authorization
- Fine-grained permission system

### Security Hardening
- HTTPS enforcement
- Anti-forgery token validation
- Account lockout after failed login attempts
- Password complexity policies
- Password expiration policies
- Security event logging
- Comprehensive audit trails
- CORS policies

---

## Monitoring & Health Checks

### Health Check Endpoint
```bash
curl -k https://localhost:44367/health-status
```

**Response:**
```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.0123456",
  "entries": {
    "database": {
      "status": "Healthy",
      "duration": "00:00:00.0098765"
    },
    "rabbitmq": {
      "status": "Healthy",
      "duration": "00:00:00.0024691"
    }
  }
}
```

### Logging
- Structured logging with Serilog
- Console and file outputs
- Configurable log levels
- Request/response logging
- Performance logging

---

## RabbitMQ Integration

### Published Events
The service publishes domain events to RabbitMQ:
- `UserCreatedEvent` - New user registration
- `UserUpdatedEvent` - User profile updates
- `UserDeletedEvent` - User deletion
- `RoleChangedEvent` - User role changes
- `LoginSuccessEvent` - Successful login
- `LoginFailedEvent` - Failed login attempt

### Configuration
- **Exchange**: `SFMS.InvestorManagement`
- **Client Name**: `IdentityService`
- **Virtual Host**: `sfms`

### Verify Connection
1. RabbitMQ Management: http://localhost:15672
2. Login: `sfms` / `changeme_rabbit`
3. Check **Connections** tab for "IdentityService"

---

## Multi-Tenancy

The service supports multi-tenancy out-of-the-box:
- Tenant-specific users and roles
- Tenant-specific connection strings
- Data isolation at database level
- Shared database with tenant discriminator
- Tenant administration APIs

---

## Production Deployment

### Environment Variables
```bash
# Database
export ConnectionStrings__Default="<production-connection-string>"

# Authentication
export AuthServer__CertificatePassPhrase="<strong-passphrase>"
export StringEncryption__DefaultPassPhrase="<strong-passphrase>"

# RabbitMQ
export RabbitMQ__Connections__Default__Password="<rabbitmq-password>"

# Redis (optional)
export Redis__Configuration="<redis-connection-string>"
```

### Change Default Admin Password
**CRITICAL**: First action after deployment
```bash
curl -k -X POST https://your-domain/api/account/change-password \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {access_token}" \
  -d '{
    "currentPassword": "1q2w3E*",
    "newPassword": "NewStrongPassword@2026!"
  }'
```

### Generate Production Certificate
```bash
dotnet dev-certs https -v -ep openiddict.pfx -p <your-strong-passphrase>
```

Place `openiddict.pfx` in the application root directory.

### Database Migration in Production
```bash
cd src/IdentityService.DbMigrator
dotnet run
```

Or apply migrations directly:
```bash
dotnet ef database update --project src/IdentityService.EntityFrameworkCore --startup-project src/IdentityService.HttpApi.Host
```

---

## Integration with Other Services

### Configure Other Services
In other SFMS services (e.g., InvestorProfileService), add to `appsettings.json`:

```json
{
  "AuthServer": {
    "Authority": "https://localhost:44367",
    "RequireHttpsMetadata": true,
    "Audience": "IdentityService"
  }
}
```

### Register Client in IdentityService
Add client application in OpenIddict seed:

File: `src/IdentityService.Domain/OpenIddict/OpenIddictDataSeedContributor.cs`

```csharp
await CreateApplicationAsync(
    name: "InvestorProfileService",
    type: OpenIddictConstants.ClientTypes.Confidential,
    consentType: OpenIddictConstants.ConsentTypes.Implicit,
    displayName: "Investor Profile Service",
    secret: "your-client-secret",
    permissions: new List<string>
    {
        OpenIddictConstants.Permissions.Endpoints.Token,
        OpenIddictConstants.Permissions.GrantTypes.ClientCredentials,
        OpenIddictConstants.Permissions.Prefixes.Scope + "IdentityService"
    }
);
```

---

## Development

### Build
```bash
dotnet build
```

### Run Tests
```bash
dotnet test
```

### Create Migration
```bash
cd src/IdentityService.EntityFrameworkCore
dotnet ef migrations add MigrationName --startup-project ../IdentityService.HttpApi.Host
```

### Apply Migration
```bash
dotnet ef database update --startup-project ../IdentityService.HttpApi.Host
```

---

## Troubleshooting

### Database Connection Failed
```bash
# Check PostgreSQL status
docker ps | grep postgres

# View PostgreSQL logs
docker logs sfms-postgres

# Restart PostgreSQL
docker-compose restart postgres
```

### RabbitMQ Connection Failed
```bash
# Check RabbitMQ status
docker ps | grep rabbitmq

# View RabbitMQ logs
docker logs sfms-rabbitmq

# Ensure VirtualHost is set correctly in appsettings.json
```

### Port Already in Use
Change port in:
- `appsettings.json` (App:SelfUrl, AuthServer:Authority)
- `Properties/launchSettings.json` (applicationUrl)

### Certificate Issues
```bash
# Trust development certificate
dotnet dev-certs https --trust

# Or generate new certificate
dotnet dev-certs https --clean
dotnet dev-certs https -ep openiddict.pfx -p 71453060-8079-43f2-bf88-7f7c5a7d60d6
```

---

## Documentation

- **[IMPLEMENTATION_SUMMARY.md](./IMPLEMENTATION_SUMMARY.md)** - Complete implementation details
- **[QUICKSTART.md](./QUICKSTART.md)** - Quick start guide with examples
- **[ABP Framework Docs](https://abp.io/docs/latest)** - ABP Framework documentation
- **[ABP Identity Module](https://abp.io/docs/latest/modules/identity)** - Identity module docs
- **[OpenIddict Docs](https://documentation.openiddict.com/)** - OpenIddict documentation
- **[Service Development Guide](../../docs/technical/SERVICE_DEVELOPMENT_GUIDE.md)** - SFMS development guide

---

## Support

For issues or questions:
1. Check the documentation files in this directory
2. Review ABP Framework documentation
3. Consult the SFMS development team

---

## Verification Checklist

- ✅ Project builds successfully
- ✅ Database migration runs without errors
- ✅ Service starts on configured port (44367)
- ✅ Swagger UI is accessible
- ✅ Database tables created (38 tables)
- ✅ RabbitMQ connection established
- ✅ Health check endpoint responds
- ✅ Default admin user seeded
- ✅ OpenIddict configured
- ✅ JWT token generation works
- ✅ User management APIs available
- ✅ Role management APIs available
- ✅ Permission management APIs available
- ✅ Multi-tenancy enabled

---

## License

Copyright © 2026 Smart Fund Management System
All rights reserved.

---

**Version**: 1.0.0
**Last Updated**: January 11, 2026
**Status**: Production Ready ✅
