# Identity Service Authentication Issue Diagnosis

## Issue Summary
Authentication problems when using IdentityService with the frontend application.

## Configuration Check

### 1. IdentityService Configuration ✅ FIXED
**File**: `modules/InvestorManagement/services/IdentityService/src/IdentityService.HttpApi.Host/appsettings.json`

**Issue**: Missing `RedirectAllowedUrls` and `CorsOrigins` configuration.

**Fix Applied**: Added the following to `App` section:
```json
"RedirectAllowedUrls": "http://localhost:3000,https://localhost:3000,http://localhost:3001,https://localhost:3001",
"CorsOrigins": "http://localhost:3000,https://localhost:3000,http://localhost:3001,https://localhost:3001"
```

**Why This Matters**:
- `RedirectAllowedUrls`: ABP Framework uses this to validate redirect URIs during OAuth flow. Without this, redirects to the frontend callback URL will be rejected.
- `CorsOrigins`: Allows the frontend to make cross-origin requests to the IdentityService.

### 2. OpenIddict Client Configuration
**File**: `modules/InvestorManagement/services/IdentityService/src/IdentityService.DbMigrator/appsettings.json`

**Current Configuration**:
- ClientId: `InvestorPortal_App`
- ClientSecret: `1q2w3e*`
- RootUrl: `http://localhost:3000`
- Redirect URI: `http://localhost:3000/api/auth/callback/abp`

**Status**: ✅ Configuration looks correct

### 3. Frontend Environment Variables
**Required Variables** (check `.env.local`):
```
NEXTAUTH_URL=http://localhost:3000
NEXTAUTH_SECRET=<your-secret-key>
NEXT_PUBLIC_AUTH_AUTHORITY=https://localhost:44301
NEXT_PUBLIC_CLIENT_ID=InvestorPortal_App
AUTH_CLIENT_SECRET=1q2w3e*
AUTH_ACCEPT_SELF_SIGNED_CERTS=true  # Development only
```

**Note**: `.env.local` files are gitignored, so verify these are set correctly.

### 4. NextAuth Provider Configuration
**File**: `smartfund-frontend/packages/auth/src/nextauth.config.ts`

**Current Setup**:
- Provider ID: `abp` (creates callback at `/api/auth/callback/abp`)
- Well-known endpoint: `${authority}/.well-known/openid-configuration`
- Token endpoint auth: `client_secret_post`
- PKCE: Enabled ✅
- Scopes: `openid profile email phone roles offline_access SmartFundManagementSystemApplication`

**Status**: ✅ Configuration looks correct

## Common Issues to Check

### Issue 1: Redirect URI Mismatch
**Symptom**: Error during OAuth callback, redirect URI doesn't match.

**Check**:
1. IdentityService database has redirect URI: `http://localhost:3000/api/auth/callback/abp`
2. NextAuth is using provider ID `abp` (creates `/api/auth/callback/abp`)
3. `NEXTAUTH_URL` environment variable matches the frontend URL

**Solution**: Ensure all three match exactly.

### Issue 2: Client Secret Mismatch
**Symptom**: Token exchange fails with "invalid_client" error.

**Check**:
1. Database has client secret: `1q2w3e*`
2. Frontend `.env.local` has: `AUTH_CLIENT_SECRET=1q2w3e*`
3. No extra spaces or encoding issues

**Solution**: Verify secrets match exactly (case-sensitive).

### Issue 3: CORS Issues
**Symptom**: Browser console shows CORS errors when making requests.

**Check**:
1. IdentityService CORS configuration includes frontend origin
2. Frontend is making requests from the correct origin
3. Credentials are being sent correctly

**Solution**: Already configured in code (development mode adds localhost:3000 automatically).

### Issue 4: SSL Certificate Issues
**Symptom**: Requests fail with certificate errors.

**Check**:
1. `AUTH_ACCEPT_SELF_SIGNED_CERTS=true` is set in frontend `.env.local`
2. HTTPS agent is configured to accept self-signed certs (already done in code)

**Solution**: Ensure environment variable is set.

### Issue 5: Database Client Not Seeded
**Symptom**: Client doesn't exist in database.

**Check**:
1. Run DbMigrator to seed OpenIddict clients
2. Verify client exists in database:
   ```sql
   SELECT * FROM "OpenIddictApplications" WHERE "ClientId" = 'InvestorPortal_App';
   ```

**Solution**: Run the DbMigrator if client is missing.

## Testing Steps

### Step 1: Verify IdentityService is Running
```powershell
# Check if service is listening
netstat -ano | findstr ":44301"

# Test OpenID configuration
Invoke-RestMethod -Uri "https://localhost:44301/.well-known/openid-configuration" -SkipCertificateCheck
```

### Step 2: Verify Frontend is Running
```powershell
# Check if frontend is listening
netstat -ano | findstr ":3000"

# Test frontend
Invoke-WebRequest -Uri "http://localhost:3000" -UseBasicParsing
```

### Step 3: Test Authentication Flow
1. Navigate to `http://localhost:3000/auth/signin`
2. Click "Sign In with ABP Framework"
3. Should redirect to `https://localhost:44301/Account/Login`
4. Enter credentials (admin/1q2w3E*)
5. Should redirect back to frontend callback
6. Should complete authentication

### Step 4: Check Browser Console
- Open browser DevTools (F12)
- Check Console tab for errors
- Check Network tab for failed requests
- Look for CORS errors, 401/403 errors, or redirect issues

### Step 5: Check Server Logs
- IdentityService logs (console output)
- Frontend NextAuth logs (server-side console)
- Look for authentication errors, token exchange failures

## Next Steps

1. **Restart IdentityService** after configuration changes
2. **Verify environment variables** in frontend `.env.local`
3. **Test the authentication flow** using browser
4. **Check logs** for specific error messages
5. **Verify database** has the correct client configuration

## Files Modified

1. ✅ `modules/InvestorManagement/services/IdentityService/src/IdentityService.HttpApi.Host/appsettings.json`
   - Added `RedirectAllowedUrls` and `CorsOrigins` configuration

## Files to Check (Not Modified)

1. `smartfund-frontend/apps/investor-portal/.env.local` - Verify environment variables
2. Database - Verify OpenIddict client exists and is configured correctly
3. Browser console - Check for runtime errors
