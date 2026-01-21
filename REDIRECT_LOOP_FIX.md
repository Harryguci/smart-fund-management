# Redirect Loop Fix Summary

## Issue
Infinite redirect loop between sign-in page and dashboard page. User clicks sign-in button and gets stuck in a redirect loop.

## Root Cause Analysis

1. **Session API Returns Valid Session**: The `/api/auth/session` endpoint returns a valid authenticated session with accessToken and idToken.

2. **useSession() Hook Stuck in Loading**: The `useSession()` hook remains in "loading" state indefinitely, preventing proper authentication checks.

3. **Redirect Logic Triggers**: Because session status never resolves from "loading", the redirect logic never executes properly, causing the loop.

## Fixes Applied

### 1. Session Callback Error Handling
**File**: `smartfund-frontend/packages/auth/src/nextauth.config.ts`
- Added try-catch block in session callback
- Ensured session always returns a valid object (never null/undefined)
- Added fallback session object on error

### 2. SessionProvider Configuration
**File**: `smartfund-frontend/apps/investor-portal/src/components/providers.tsx`
- Added `basePath="/api/auth"` to explicitly set API route path
- Configured `refetchInterval={5 * 60}` to reduce frequent polling
- Set `refetchOnWindowFocus={false}` to prevent flickering

### 3. Redirect Loop Prevention
**Files**: 
- `smartfund-frontend/apps/investor-portal/src/app/auth/signin/page.tsx`
- `smartfund-frontend/apps/investor-portal/src/app/dashboard/layout.tsx`
- `smartfund-frontend/apps/investor-portal/src/app/page.tsx`

- Added `useRef` guards to prevent multiple redirects
- Added pathname checks to prevent redirects when already on target page
- Added small delays to ensure session is fully established before redirecting

### 4. JWT Callback Improvements
**File**: `smartfund-frontend/packages/auth/src/nextauth.config.ts`
- Improved refresh token error handling
- Prevented infinite refresh loops
- Added checks for refresh token availability

## Testing Steps

1. Clear browser cookies/localStorage for localhost:3000
2. Navigate to http://localhost:3000
3. Click "Sign In" button
4. Complete OAuth flow
5. Verify redirect to dashboard without loops

## Next Steps if Issue Persists

1. Check Next.js dev server console logs for errors
2. Verify environment variables are set correctly:
   - `NEXTAUTH_URL=http://localhost:3000`
   - `NEXTAUTH_SECRET=<secret>`
   - `NEXT_PUBLIC_AUTH_AUTHORITY=https://localhost:44301`
   - `NEXT_PUBLIC_CLIENT_ID=InvestorPortal_App`
   - `AUTH_CLIENT_SECRET=1q2w3e*`

3. Check browser console for errors
4. Verify IdentityService is running and accessible
5. Check if session cookies are being set properly

## Potential Additional Fixes

If the issue persists, consider:
1. Removing `refetchInterval` temporarily to test
2. Adding explicit `NEXTAUTH_URL` environment variable
3. Checking if there's a CORS issue preventing session fetch
4. Verifying NextAuth secret is properly configured
