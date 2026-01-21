# SmartFund Authentication Data Flow

This document describes the complete authentication flow for login, logout, and token refresh in the SmartFund system.

**Last Updated**: January 2026

---

## Table of Contents

1. [System Architecture Overview](#system-architecture-overview)
2. [Login Flow](#1-login-flow-oauth2-authorization-code--pkce)
3. [Token Refresh Flow](#2-token-refresh-flow)
4. [Logout Flow](#3-logout-flow)
5. [API Gateway Token Validation](#4-api-gateway-token-validation)
6. [Key Endpoints Summary](#5-key-endpoints-summary)
7. [Token Structure](#6-token-structure)
8. [Security Features](#7-security-features)
9. [Configuration Reference](#8-configuration-reference)
10. [Troubleshooting](#9-troubleshooting)

---

## System Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                     SMARTFUND AUTHENTICATION ARCHITECTURE                    │
└─────────────────────────────────────────────────────────────────────────────┘

┌─────────────────────┐      ┌─────────────────────┐      ┌─────────────────────┐
│   Frontend Apps     │      │    API Gateway      │      │  IdentityService    │
│   (Next.js)         │      │    (YARP)           │      │  (ABP + OpenIddict) │
│   Port 3000/3001    │      │    Port 5000        │      │  Port 44301         │
└─────────────────────┘      └─────────────────────┘      └─────────────────────┘
         │                            │                            │
         │ 1. OAuth2 Auth Code Flow   │                            │
         ├────────────────────────────────────────────────────────►│
         │                            │                            │
         │ 2. API calls with Bearer   │                            │
         ├───────────────────────────►│                            │
         │                            │ 3. Validate JWT            │
         │                            ├───────────────────────────►│
         │                            │    (JWKS lookup)           │
         │                            │                            │
         │                            │ 4. Forward to services     │
         │                            ├───────────────────────────►│
```

### Components

| Component | Technology | Port | Purpose |
|-----------|------------|------|---------|
| Frontend | Next.js + NextAuth.js | 3000, 3001 | User interface, OAuth client |
| API Gateway | YARP (Reverse Proxy) | 5000 | Request routing, JWT validation |
| IdentityService | ABP Framework + OpenIddict | 44301 | OAuth2/OIDC server, user management |
| Backend Services | ABP Framework | Various | Business logic APIs |

---

## 1. Login Flow (OAuth2 Authorization Code + PKCE)

The system uses the **OAuth2 Authorization Code flow with PKCE** (Proof Key for Code Exchange) for secure authentication.

### Sequence Diagram

```
┌──────────────┐         ┌──────────────┐         ┌──────────────────────┐
│   Browser    │         │  NextAuth.js │         │    IdentityService   │
│              │         │  (Backend)   │         │    (OpenIddict)      │
└──────┬───────┘         └──────┬───────┘         └──────────┬───────────┘
       │                        │                            │
       │ 1. Click "Sign In"     │                            │
       ├───────────────────────►│                            │
       │                        │                            │
       │ 2. Generate PKCE:      │                            │
       │    code_verifier       │                            │
       │    code_challenge      │                            │
       │                        │                            │
       │ 3. Redirect to /connect/authorize                   │
       │    ?client_id=InvestorPortal_App                    │
       │    &redirect_uri=.../api/auth/callback/abp          │
       │    &response_type=code                              │
       │    &scope=openid profile email offline_access...    │
       │    &code_challenge=[PKCE]                           │
       │    &state=[CSRF token]                              │
       ├─────────────────────────────────────────────────────►│
       │                        │                            │
       │◄─────────────────────────────────────────────────────┤
       │ 4. ABP Login Page      │                            │
       │                        │                            │
       │ 5. User enters credentials                          │
       ├─────────────────────────────────────────────────────►│
       │                        │                            │
       │ 6. Redirect with authorization code                 │
       │    ?code=[auth_code]&state=[state]                  │
       │◄─────────────────────────────────────────────────────┤
       │                        │                            │
       │ 7. Callback to NextAuth│                            │
       ├───────────────────────►│                            │
       │                        │                            │
       │                        │ 8. POST /connect/token     │
       │                        │    grant_type=authorization_code
       │                        │    code=[auth_code]        │
       │                        │    code_verifier=[PKCE]    │
       │                        │    client_id=InvestorPortal_App
       │                        │    client_secret=1q2w3e*   │
       │                        ├───────────────────────────►│
       │                        │                            │
       │                        │ 9. Token Response:         │
       │                        │    access_token            │
       │                        │    refresh_token           │
       │                        │    id_token                │
       │                        │◄───────────────────────────┤
       │                        │                            │
       │ 10. Set httpOnly cookie│                            │
       │     (encrypted JWT)    │                            │
       │◄───────────────────────┤                            │
       │                        │                            │
       │ 11. Redirect to app    │                            │
       ▼                        ▼                            ▼
```

### Step-by-Step Process

1. **User initiates login**: Clicks "Sign In" button on the frontend
2. **PKCE generation**: NextAuth generates `code_verifier` and `code_challenge` (SHA-256)
3. **Authorization redirect**: Browser redirects to IdentityService's `/connect/authorize` endpoint
4. **Login page**: ABP Framework displays the login form
5. **Credential submission**: User enters username/password
6. **Authorization code**: IdentityService validates credentials and returns authorization code
7. **Callback**: Browser redirects to NextAuth callback endpoint
8. **Token exchange**: NextAuth backend exchanges authorization code for tokens
9. **Token response**: IdentityService returns access_token, refresh_token, and id_token
10. **Session storage**: NextAuth encrypts tokens and stores in httpOnly cookie
11. **Redirect**: User is redirected to the application (authenticated)

### Authorization Request Parameters

```
GET /connect/authorize
  ?client_id=InvestorPortal_App
  &redirect_uri=http://localhost:3000/api/auth/callback/abp
  &response_type=code
  &scope=openid profile email phone roles offline_access SmartFundManagementSystemApplication
  &code_challenge=[BASE64_URL_ENCODED_SHA256_HASH]
  &code_challenge_method=S256
  &state=[RANDOM_STATE_VALUE]
```

### Token Request (Backend)

```http
POST /connect/token
Content-Type: application/x-www-form-urlencoded

grant_type=authorization_code
&code=[AUTHORIZATION_CODE]
&code_verifier=[ORIGINAL_CODE_VERIFIER]
&client_id=InvestorPortal_App
&client_secret=1q2w3e*
&redirect_uri=http://localhost:3000/api/auth/callback/abp
```

### Token Response

```json
{
  "access_token": "eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9...",
  "token_type": "Bearer",
  "expires_in": 3600,
  "refresh_token": "CfDJ8Ej7X7nWJ8Pf...",
  "id_token": "eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9...",
  "scope": "openid profile email phone roles offline_access SmartFundManagementSystemApplication"
}
```

---

## 2. Token Refresh Flow

Tokens are automatically refreshed when the access token expires.

### Sequence Diagram

```
┌──────────────┐         ┌──────────────┐         ┌──────────────────────┐
│   Browser    │         │  NextAuth.js │         │    IdentityService   │
└──────┬───────┘         └──────┬───────┘         └──────────┬───────────┘
       │                        │                            │
       │ 1. Request with session│                            │
       ├───────────────────────►│                            │
       │                        │                            │
       │                 2. JWT Callback checks:             │
       │                    Date.now() >= accessTokenExpires?│
       │                        │                            │
       │                    YES: Token expired               │
       │                        │                            │
       │                        │ 3. POST /connect/token     │
       │                        │    grant_type=refresh_token│
       │                        │    refresh_token=[token]   │
       │                        │    client_id/secret        │
       │                        ├───────────────────────────►│
       │                        │                            │
       │                        │ 4. New tokens:             │
       │                        │    access_token (new)      │
       │                        │    refresh_token (rotated) │
       │                        │◄───────────────────────────┤
       │                        │                            │
       │ 5. Updated session     │                            │
       │◄───────────────────────┤                            │
       ▼                        ▼                            ▼
```

### Refresh Token Request

```http
POST /connect/token
Content-Type: application/x-www-form-urlencoded

grant_type=refresh_token
&refresh_token=[REFRESH_TOKEN]
&client_id=InvestorPortal_App
&client_secret=1q2w3e*
```

### Implementation (NextAuth JWT Callback)

```typescript
async jwt({ token, account, profile }): Promise<JWT> {
  // Initial sign in - store tokens
  if (account && profile) {
    return {
      ...token,
      accessToken: account.access_token,
      refreshToken: account.refresh_token,
      idToken: account.id_token,
      accessTokenExpires: account.expires_at * 1000,
      user: profile,
    };
  }

  // Return previous token if not expired
  if (Date.now() < (token.accessTokenExpires as number)) {
    return token;
  }

  // Access token expired, refresh it
  return refreshAccessToken(token, authority, clientId, clientSecret);
}
```

---

## 3. Logout Flow

The logout process involves both the frontend (NextAuth) and backend (IdentityService) to ensure complete session termination.

### Sequence Diagram

```
┌──────────────┐         ┌──────────────┐         ┌──────────────────────┐
│   Browser    │         │  NextAuth.js │         │    IdentityService   │
└──────┬───────┘         └──────┬───────┘         └──────────┬───────────┘
       │                        │                            │
       │ 1. Navigate to /auth/signout                        │
       ├───────────────────────►│                            │
       │                        │                            │
       │ 2. Fetch /.well-known/openid-configuration          │
       │    (get end_session_endpoint)                       │
       ├─────────────────────────────────────────────────────►│
       │◄─────────────────────────────────────────────────────┤
       │                        │                            │
       │ 3. Set sessionStorage  │                            │
       │    "abp_logout_in_progress" = true                  │
       │                        │                            │
       │ 4. Redirect to /connect/endsession                  │
       │    ?id_token_hint=[id_token]                        │
       │    &post_logout_redirect_uri=http://localhost:3000  │
       ├─────────────────────────────────────────────────────►│
       │                        │                            │
       │                        │ 5. ABP clears:             │
       │                        │    - Session cookies       │
       │                        │    - OpenIddict grants     │
       │                        │    - Revokes tokens        │
       │                        │                            │
       │ 6. Redirect to post_logout_redirect_uri             │
       │◄─────────────────────────────────────────────────────┤
       │                        │                            │
       │ 7. useEffect detects   │                            │
       │    sessionStorage flag │                            │
       │                        │                            │
       │ 8. Call signOut()      │                            │
       ├───────────────────────►│                            │
       │                        │                            │
       │                        │ 9. signOut event calls     │
       │                        │    logoutFromAbpServer()   │
       │                        │    (fallback API call)     │
       │                        ├───────────────────────────►│
       │                        │                            │
       │ 10. Clear NextAuth     │                            │
       │     session cookie     │                            │
       │◄───────────────────────┤                            │
       │                        │                            │
       │ 11. Redirect to /      │                            │
       ▼                        ▼                            ▼
```

### OIDC Logout Request

```
GET /connect/endsession
  ?id_token_hint=[ID_TOKEN]
  &post_logout_redirect_uri=http://localhost:3000
```

### Frontend Implementation

```typescript
const handleAbpLogout = async () => {
  // 1. Get OpenID configuration
  const openIdConfig = await fetch(
    `${authority}/.well-known/openid-configuration`
  ).then(res => res.json());

  // 2. Build logout URL
  const logoutUrl = new URL(openIdConfig.end_session_endpoint);
  logoutUrl.searchParams.set("id_token_hint", session.idToken);
  logoutUrl.searchParams.set("post_logout_redirect_uri", window.location.origin);

  // 3. Set flag for return detection
  sessionStorage.setItem("abp_logout_in_progress", "true");

  // 4. Redirect to IdentityService logout
  window.location.href = logoutUrl.toString();
};
```

---

## 4. API Gateway Token Validation

The API Gateway validates JWT tokens before forwarding requests to backend services.

### Sequence Diagram

```
┌──────────────┐         ┌──────────────┐         ┌──────────────────────┐
│   Frontend   │         │  API Gateway │         │    Backend Service   │
└──────┬───────┘         └──────┬───────┘         └──────────┬───────────┘
       │                        │                            │
       │ 1. GET /api/investors/v1/profile                    │
       │    Authorization: Bearer [access_token]             │
       ├───────────────────────►│                            │
       │                        │                            │
       │                 2. JwtBearer Middleware:            │
       │                    - Extract token from header      │
       │                    - Fetch JWKS from Authority      │
       │                    - Validate signature (RS256)     │
       │                    - Check expiration               │
       │                    - Verify audience                │
       │                    - Extract claims (sub, roles)    │
       │                        │                            │
       │                 3. Authorization Policy:            │
       │                    "RequireAuthenticated"           │
       │                        │                            │
       │                        │ 4. Forward request         │
       │                        │    + X-User-Id header      │
       │                        │    + X-Request-Id header   │
       │                        ├───────────────────────────►│
       │                        │                            │
       │                        │ 5. Response                │
       │                        │◄───────────────────────────┤
       │ 6. Response            │                            │
       │◄───────────────────────┤                            │
       ▼                        ▼                            ▼
```

### JWT Validation Steps

1. **Extract token**: From `Authorization: Bearer [token]` header
2. **Fetch JWKS**: Get public keys from `/.well-known/openid-configuration` -> `jwks_uri`
3. **Validate signature**: Verify token was signed by IdentityService (RS256)
4. **Check claims**:
   - `iss` (issuer) matches configured Authority
   - `aud` (audience) includes expected audience
   - `exp` (expiration) > current time
   - `nbf` (not before) <= current time
5. **Extract user info**: `sub` (user ID), `roles`, `email`, etc.
6. **Apply authorization policy**: Check if user meets route requirements

### Gateway Configuration

```json
{
  "Authentication": {
    "JwtBearer": {
      "Authority": "https://localhost:44301",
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

### Route Protection

```json
{
  "ReverseProxy": {
    "Routes": {
      "identity-v1-route": {
        "ClusterId": "identity-cluster",
        "Match": { "Path": "/api/identity/v1/{**catch-all}" }
        // No AuthorizationPolicy - public route
      },
      "investor-profile-v1-route": {
        "ClusterId": "investor-profile-cluster",
        "AuthorizationPolicy": "RequireAuthenticated",
        "Match": { "Path": "/api/investors/v1/{**catch-all}" }
      },
      "audit-v1-route": {
        "ClusterId": "audit-cluster",
        "AuthorizationPolicy": "AdminOnly",
        "Match": { "Path": "/api/audit/v1/{**catch-all}" }
      }
    }
  }
}
```

---

## 5. Key Endpoints Summary

| Endpoint | Method | Purpose | Auth Required |
|----------|--------|---------|---------------|
| `/.well-known/openid-configuration` | GET | OIDC Discovery metadata | No |
| `/connect/authorize` | GET | Start OAuth authorization flow | No |
| `/connect/token` | POST | Exchange code/refresh for tokens | Client credentials |
| `/connect/userinfo` | GET | Get authenticated user profile | Bearer token |
| `/connect/endsession` | GET | OIDC logout | id_token_hint |
| `/api/auth/callback/abp` | GET | NextAuth OAuth callback | Authorization code |

### OIDC Discovery Response

```json
{
  "issuer": "https://localhost:44301",
  "authorization_endpoint": "https://localhost:44301/connect/authorize",
  "token_endpoint": "https://localhost:44301/connect/token",
  "userinfo_endpoint": "https://localhost:44301/connect/userinfo",
  "end_session_endpoint": "https://localhost:44301/connect/endsession",
  "jwks_uri": "https://localhost:44301/.well-known/openid-configuration/jwks",
  "scopes_supported": ["openid", "profile", "email", "phone", "roles", "offline_access"],
  "response_types_supported": ["code"],
  "grant_types_supported": ["authorization_code", "refresh_token", "client_credentials", "password"],
  "code_challenge_methods_supported": ["S256"]
}
```

---

## 6. Token Structure

### Access Token (JWT)

**Header:**
```json
{
  "alg": "RS256",
  "typ": "JWT",
  "kid": "key-id"
}
```

**Payload (Claims):**
```json
{
  "sub": "550e8400-e29b-41d4-a716-446655440000",
  "name": "John Investor",
  "email": "john@example.com",
  "email_verified": true,
  "given_name": "John",
  "family_name": "Investor",
  "phone_number": "+1234567890",
  "roles": ["Investor"],

  "iss": "https://localhost:44301",
  "aud": ["SFMS.ApiGateway", "SmartFundManagementSystemApplication", "IdentityService"],
  "iat": 1705017600,
  "exp": 1705021200,
  "nbf": 1705017600,
  "scope": "openid profile email phone roles offline_access SmartFundManagementSystemApplication"
}
```

### ID Token (JWT)

Used for logout (`id_token_hint`) and contains user identity information:

```json
{
  "sub": "550e8400-e29b-41d4-a716-446655440000",
  "name": "John Investor",
  "email": "john@example.com",
  "email_verified": true,

  "iss": "https://localhost:44301",
  "aud": "InvestorPortal_App",
  "iat": 1705017600,
  "exp": 1705021200,
  "auth_time": 1705017600,
  "nonce": "random-nonce-value"
}
```

### Refresh Token

- **Type**: Opaque reference token (not JWT)
- **Storage**: OpenIddict database
- **Rotation**: Optional - new refresh token issued on each use
- **Lifetime**: Configurable (typically longer than access token)

### NextAuth Session Storage

```typescript
{
  accessToken: "eyJhbGciOi...",      // For API calls
  refreshToken: "CfDJ8Ej7...",       // For token refresh
  idToken: "eyJhbGciOi...",          // For logout (id_token_hint)
  accessTokenExpires: 1705021200000, // Expiration timestamp (ms)
  user: {
    id: "550e8400-e29b-41d4-a716-446655440000",
    name: "John Investor",
    email: "john@example.com"
  }
}
```

---

## 7. Security Features

| Feature | Purpose | Implementation |
|---------|---------|----------------|
| **PKCE** | Prevent authorization code interception | `code_verifier` + `code_challenge` (SHA-256) |
| **State Parameter** | CSRF protection | Random state validated on callback |
| **httpOnly Cookies** | XSS protection | NextAuth session stored in httpOnly cookie |
| **RS256 Signing** | Token authenticity | Asymmetric signing with RSA keys |
| **Audience Validation** | Prevent token misuse | Gateway validates `aud` claim |
| **Token Rotation** | Limit refresh token exposure | New refresh token on each use |
| **HTTPS** | Transport security | All endpoints require HTTPS |

### PKCE Flow

1. **Generate code_verifier**: Random 43-128 character string
2. **Calculate code_challenge**: `BASE64URL(SHA256(code_verifier))`
3. **Send code_challenge**: With authorization request
4. **Send code_verifier**: With token request
5. **Server validates**: `SHA256(code_verifier) == code_challenge`

---

## 8. Configuration Reference

### Frontend Environment Variables

```bash
# .env.local
NEXTAUTH_URL=http://localhost:3000
NEXTAUTH_SECRET=your-super-secret-key-change-in-production

NEXT_PUBLIC_API_URL=https://localhost:5000
NEXT_PUBLIC_AUTH_AUTHORITY=https://localhost:44301
NEXT_PUBLIC_CLIENT_ID=InvestorPortal_App

AUTH_CLIENT_SECRET=1q2w3e*
AUTH_ACCEPT_SELF_SIGNED_CERTS=true  # Development only
```

### IdentityService Configuration

```json
{
  "App": {
    "SelfUrl": "https://localhost:44301"
  },
  "AuthServer": {
    "Authority": "https://localhost:44301",
    "RequireHttpsMetadata": true,
    "CertificatePassPhrase": "your-certificate-passphrase"
  }
}
```

### OpenIddict Client Registration

```csharp
// OpenIddictDataSeedContributor.cs
await CreateOrUpdateApplicationAsync(
    applicationType: OpenIddictConstants.ApplicationTypes.Web,
    name: "InvestorPortal_App",
    type: OpenIddictConstants.ClientTypes.Confidential,
    consentType: OpenIddictConstants.ConsentTypes.Implicit,
    displayName: "Investor Portal Application",
    secret: "1q2w3e*",
    grantTypes: new List<string>
    {
        OpenIddictConstants.GrantTypes.AuthorizationCode,
        OpenIddictConstants.GrantTypes.RefreshToken
    },
    scopes: new List<string>
    {
        "address", "email", "phone", "profile", "roles",
        "offline_access", "IdentityService", "SmartFundManagementSystemApplication"
    },
    redirectUris: new List<string> { "http://localhost:3000/api/auth/callback/abp" },
    postLogoutRedirectUris: new List<string> { "http://localhost:3000" }
);
```

---

## 9. Troubleshooting

### Common Errors

#### "CORS policy execution failed"

**Cause**: Request origin not in allowed CORS origins

**Solution**: Add the origin to CORS configuration in IdentityService:

```csharp
// IdentityServiceHttpApiHostModule.cs
builder
    .WithOrigins(corsOrigins)  // Add your origin here
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials();
```

#### "The provided antiforgery token was meant for a different claims-based user"

**Cause**: Calling `/api/account/login` endpoint (MVC form endpoint, not API)

**Solution**: Use `/connect/token` endpoint for API authentication:

```bash
curl -X POST https://localhost:44301/connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=password" \
  -d "client_id=IdentityService_App" \
  -d "username=admin" \
  -d "password=1q2w3E*" \
  -d "scope=openid profile email IdentityService"
```

#### "OAuthSignin Error"

**Cause**: IdentityService not running or misconfigured

**Solution**:
1. Verify IdentityService is running on port 44301
2. Check Authority URL in frontend configuration
3. Verify SSL certificate is trusted (or set `AUTH_ACCEPT_SELF_SIGNED_CERTS=true`)

#### "RefreshAccessTokenError"

**Cause**: Refresh token expired or revoked

**Solution**: User must re-login to obtain new tokens

#### "Token validation failed" (401 from Gateway)

**Cause**: Expired token, invalid signature, or wrong audience

**Solution**:
1. Check token expiration
2. Verify audience configuration matches
3. Ensure JWKS endpoint is accessible

### Testing Authentication

#### Using Swagger UI (Authorization Code Flow)

1. Open `https://localhost:44301/swagger`
2. Click **Authorize** button (lock icon)
3. Enter `IdentityService_Swagger` as client_id
4. Select scopes: `openid`, `profile`, `email`, `IdentityService`
5. Click **Authorize**
6. Login with credentials
7. Swagger requests will include Bearer token

#### Using curl/Postman (Password Grant)

```bash
curl -k -X POST https://localhost:44301/connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=password" \
  -d "client_id=IdentityService_App" \
  -d "username=admin" \
  -d "password=1q2w3E*" \
  -d "scope=openid profile email IdentityService"
```

---

## Related Documentation

- [ABP Framework OpenIddict Documentation](https://abp.io/docs/latest/modules/openiddict)
- [NextAuth.js Documentation](https://next-auth.js.org/getting-started/introduction)
- [OAuth 2.0 RFC 6749](https://tools.ietf.org/html/rfc6749)
- [OpenID Connect Core 1.0](https://openid.net/specs/openid-connect-core-1_0.html)
- [PKCE RFC 7636](https://tools.ietf.org/html/rfc7636)
