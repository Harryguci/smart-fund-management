# Identity & Access Service

## Overview
This service handles user authentication, authorization, and identity management using ABP Framework.

## Technology Stack
- **Framework**: ABP Framework
- **Authentication**: ABP Identity / Duende IdentityServer
- **Database**: PostgreSQL
- **Communication**: gRPC + REST API

## Key Features
- User registration and login
- OTP verification
- Two-factor authentication (2FA)
- JWT token management
- Password management
- Session management

## API Endpoints
```
POST /api/auth/register
POST /api/auth/login
POST /api/auth/verify-otp
POST /api/auth/enable-2fa
POST /api/auth/logout
POST /api/auth/refresh-token
```

## Database Tables
- Users
- Roles
- Permissions
- UserTokens
- UserLogins

## Dependencies
- Volo.Abp.Identity
- Volo.Abp.IdentityServer
- Npgsql.EntityFrameworkCore.PostgreSQL

## Status
🚧 Setup phase - Not implemented yet
