# SmartFund Management System - Next.js Frontend

A modern Next.js frontend reimplementation of the ABP Framework React template for the SmartFund Management System.

## Features

- **Next.js 16** - Server-side rendering and static site generation
- **TypeScript** - Type-safe development
- **Tailwind CSS** - Utility-first styling
- **TanStack Query** - Powerful data fetching and caching
- **NextAuth.js** - Authentication with OAuth 2.0 / OpenID Connect
- **Radix UI** - Accessible component primitives

## ABP Framework Integration

This frontend integrates seamlessly with ABP Framework backend APIs:

- ✅ OAuth 2.0 / OpenID Connect authentication
- ✅ Permission-based authorization
- ✅ Multi-tenancy support
- ✅ Localization
- ✅ Application configuration management
- ✅ Identity management (Users & Roles)
- ✅ Tenant management
- ✅ Settings management

## Prerequisites

- Node.js 20.x or later
- npm or pnpm
- ABP Framework backend running (default: https://localhost:44346)

## Getting Started

### 1. Install Dependencies

```bash
npm install
```

### 2. Configure Environment Variables

Copy the `.env.local` file and update the values:

```env
# ABP Backend Configuration
NEXT_PUBLIC_API_URL=https://localhost:44346
NEXT_PUBLIC_AUTH_AUTHORITY=https://localhost:44346
NEXT_PUBLIC_CLIENT_ID=SmartFundManagementSystemApplication_App
NEXT_PUBLIC_REDIRECT_URI=http://localhost:3000

# NextAuth Configuration
NEXTAUTH_URL=http://localhost:3000
NEXTAUTH_SECRET=your-secret-key-change-this-in-production

# Application Configuration
NEXT_PUBLIC_APP_NAME=SmartFund Management System
```

### 3. Update ABP Backend CORS Settings

Update the `appsettings.json` in your ABP backend to allow the Next.js frontend:

```json
{
  "App": {
    "CorsOrigins": "http://localhost:3000,http://localhost:4200",
    "RedirectAllowedUrls": "http://localhost:3000,http://localhost:4200"
  }
}
```

### 4. Configure OAuth Client in ABP

You need to create an OAuth client in your ABP application. Add this to your `...DbMigrator` project's `...IdentityServerDataSeeder.cs` or configure it through the ABP admin panel:

**Client ID:** `SmartFundManagementSystemApplication_App`
**Client Secret:** `1q2w3e*` (update in `src/app/api/auth/[...nextauth]/route.ts`)
**Grant Types:** `authorization_code`, `refresh_token`
**Scopes:** `SmartFundManagementSystemApplication`, `offline_access`
**Redirect URIs:** `http://localhost:3000/api/auth/callback/abp`
**Post Logout Redirect URIs:** `http://localhost:3000`

### 5. Run the Development Server

```bash
npm run dev
```

Open [http://localhost:3000](http://localhost:3000) in your browser.

## Project Structure

```
nextapp/
├── src/
│   ├── app/                      # Next.js App Router pages
│   │   ├── api/auth/            # NextAuth.js API routes
│   │   ├── identity/            # Identity management page
│   │   ├── tenant-management/   # Tenant management page
│   │   ├── settings/            # Settings page
│   │   ├── layout.tsx           # Root layout
│   │   └── page.tsx             # Home page
│   ├── components/              # React components
│   │   ├── auth/               # Auth guards
│   │   ├── layout/             # Layout components
│   │   ├── localization/       # Localization components
│   │   └── ui/                 # UI components
│   ├── hooks/                  # Custom React hooks
│   │   └── use-auth.ts         # Authentication hooks
│   ├── lib/                    # Utilities and libraries
│   │   ├── http-client.ts      # ABP HTTP client
│   │   └── utils.ts            # Utility functions
│   ├── services/               # API services
│   │   ├── config.service.ts   # Configuration service
│   │   ├── identity.service.ts # Identity service
│   │   └── tenant.service.ts   # Tenant service
│   └── types/                  # TypeScript type definitions
│       ├── abp.ts              # ABP types
│       └── next-auth.d.ts      # NextAuth types
├── .env.local                  # Environment variables
├── next.config.ts              # Next.js configuration
├── tailwind.config.ts          # Tailwind CSS configuration
└── tsconfig.json               # TypeScript configuration
```

## Key Components

### Authentication

- **AuthGuard** - Protects routes requiring authentication
- **PermissionGuard** - Conditionally renders content based on permissions
- **useCurrentUser()** - Hook to get current user information
- **usePermission()** - Hook to check user permissions

### HTTP Client

The `httpClient` automatically handles:
- Bearer token authentication
- Tenant header injection
- Error handling and token refresh
- ABP error response parsing

### Services

- **configService** - Application configuration and localization
- **identityService** - User and role management
- **tenantService** - Tenant management

## Available Scripts

```bash
# Development server
npm run dev

# Production build
npm run build

# Start production server
npm start

# Lint code
npm run lint
```

## Authentication Flow

1. User clicks "Sign In"
2. Redirected to ABP OAuth server
3. User authenticates
4. Redirected back with authorization code
5. NextAuth exchanges code for access token
6. Access token stored in session
7. Subsequent API calls include Bearer token

## Deployment

### Build for Production

```bash
npm run build
```

### Environment Variables for Production

Ensure all environment variables are properly set in your production environment:

- Update `NEXTAUTH_SECRET` with a secure random string
- Update `NEXT_PUBLIC_API_URL` to your production API URL
- Update CORS settings in your ABP backend

## Troubleshooting

### CORS Errors

Ensure your ABP backend's `appsettings.json` includes the Next.js frontend URL in `CorsOrigins`.

### Authentication Errors

1. Verify OAuth client configuration in ABP
2. Check `NEXT_PUBLIC_CLIENT_ID` matches the client ID in ABP
3. Ensure redirect URIs are correctly configured

### API Errors

1. Check that the ABP backend is running
2. Verify `NEXT_PUBLIC_API_URL` is correct
3. Check browser console for detailed error messages

### Self-Signed Certificate Errors

If you see errors like "self-signed certificate" in development:

**This is already handled!** The application is configured to accept self-signed certificates in development mode:
- The HTTP client (`http-client.ts`) uses `rejectUnauthorized: false` in development
- NextAuth OAuth provider also accepts self-signed certs in development

**Security Note:** In production (`NODE_ENV === "production"`), certificate validation is enabled automatically for security.

## Contributing

This is a reimplementation of the ABP React template for the SmartFund project.

## License

This project is part of the SmartFund Management System.

## Resources

- [ABP Framework Documentation](https://docs.abp.io)
- [Next.js Documentation](https://nextjs.org/docs)
- [NextAuth.js Documentation](https://next-auth.js.org)
- [TanStack Query Documentation](https://tanstack.com/query)
