---
name: Micro-Frontend Architecture Plan
overview: Design and implement independent Next.js frontends for each module using a monorepo structure with Module Federation for shared components, enabling subdomain-based routing and independent development/deployment.
todos:
  - id: setup-monorepo
    content: Set up monorepo structure with pnpm workspaces at root level for all module frontends
    status: pending
  - id: create-shared-ui
    content: Create shared-ui package with Module Federation host configuration and extract shared components from nextapp/
    status: pending
  - id: create-design-system
    content: Create design-system package with design tokens, theme configuration, and Tailwind config
    status: pending
  - id: create-api-client
    content: Create api-client package with type-safe clients for all backend services across modules
    status: pending
  - id: create-investor-management-frontend
    content: Create investor-management-frontend Next.js app that integrates with all 8 Investor Management services
    status: pending
  - id: configure-subdomain-routing
    content: Configure subdomain routing for development (localhost ports) and document production setup
    status: pending
  - id: create-other-module-frontends
    content: Create frontends for other modules (Portfolio, NAV, AI Intelligence, Administration)
    status: pending
  - id: setup-build-tools
    content: Configure Turborepo or build scripts for independent builds and parallel development
    status: pending
  - id: update-documentation
    content: Create comprehensive documentation for frontend architecture, development workflow, and deployment
    status: pending
  - id: setup-cicd
    content: Configure CI/CD pipelines for independent deployment of each module frontend
    status: pending
  - id: configure-cdn
    content: Set up CDN configuration for each subdomain (Cloudflare/AWS CloudFront/Vercel Edge) with caching strategies
    status: pending
  - id: optimize-cdn-caching
    content: Configure Next.js output modes (SSG/ISR/SSR) and cache headers for optimal CDN performance
    status: pending
---

# Micro-Frontend Architecture for SmartFund System Modules

## Overview

This plan outlines how to develop independent Next.js frontends for each **module** in the SmartFund system (Investor Management, Portfolio Management, NAV Calculation, AI Intelligence, Administration & Compliance) while avoiding conflicts, enabling independent development, and maintaining a consistent user experience.

Each module frontend integrates with multiple backend microservices within that module. For example, the Investor Management frontend integrates with all 8 Investor Management services (Identity, InvestorProfile, eKYC, Compliance, Audit, FundBalance, Payment, Notification).

## Architecture Decision

**Approach**: Hybrid Monorepo with Module Federation

- **Monorepo Structure**: All module frontends in one repository for easier code sharing
- **Module Federation**: Shared components and utilities loaded at runtime
- **Subdomain Routing**: Each module frontend accessible via subdomain (investor.smartfund.com, portfolio.smartfund.com, etc.)
- **Independent Deployment**: Each module frontend can be built and deployed separately

## Project Structure

```
SmartFund/
├── frontends/                          # Root frontend directory
│   ├── packages/                       # Shared packages
│   │   ├── shared-ui/                 # Shared UI components (Module Federation host)
│   │   │   ├── src/
│   │   │   │   ├── components/        # Header, Footer, Sidebar, etc.
│   │   │   │   ├── hooks/             # Shared React hooks
│   │   │   │   ├── lib/               # Shared utilities
│   │   │   │   ├── styles/            # Global styles, theme
│   │   │   │   └── types/             # Shared TypeScript types
│   │   │   ├── package.json
│   │   │   └── next.config.ts         # Module Federation config
│   │   ├── design-system/             # Design tokens, theme config
│   │   │   ├── tokens/                # Colors, spacing, typography
│   │   │   └── package.json
│   │   └── api-client/                # Shared API client utilities
│   │       ├── src/
│   │       │   ├── investor-management/  # All 8 Investor Management services
│   │       │   │   ├── identity/
│   │       │   │   ├── investor-profile/
│   │       │   │   ├── ekyc/
│   │       │   │   └── ... (other services)
│   │       │   ├── portfolio/        # Portfolio Management services
│   │       │   ├── nav/              # NAV Calculation services
│   │       │   ├── ai/               # AI Intelligence services
│   │       │   └── admin/            # Administration services
│   │       └── package.json
│   │
│   ├── apps/                          # Module frontend applications
│   │   ├── investor-management-frontend/  # Investor Management module
│   │   │   ├── src/
│   │   │   │   ├── app/
│   │   │   │   │   ├── (routes)/
│   │   │   │   │   │   ├── identity/      # IdentityService pages
│   │   │   │   │   │   ├── investor-profile/  # InvestorProfileService pages
│   │   │   │   │   │   ├── ekyc/         # EkycService pages
│   │   │   │   │   │   ├── compliance/   # ComplianceService pages
│   │   │   │   │   │   ├── audit/        # AuditService pages
│   │   │   │   │   │   ├── fund-balance/ # FundBalanceService pages
│   │   │   │   │   │   ├── payment/      # PaymentService pages
│   │   │   │   │   │   └── notification/ # NotificationService pages
│   │   │   │   ├── components/          # Module-specific components
│   │   │   │   └── services/            # Module-specific API calls
│   │   │   ├── package.json
│   │   │   ├── next.config.ts           # Module Federation remote
│   │   │   └── .env.local
│   │   │
│   │   ├── portfolio-frontend/        # Portfolio & Transaction Management module
│   │   ├── nav-frontend/              # NAV Calculation & Accounting module
│   │   ├── ai-intelligence-frontend/  # AI Intelligence module
│   │   └── admin-frontend/            # Administration & Compliance module
│   │
│   ├── shell/                         # Optional: Shell application
│   │   ├── src/
│   │   │   └── app/
│   │   │       └── layout.tsx         # Main layout with cross-module navigation
│   │   ├── package.json
│   │   └── next.config.ts
│   │
│   ├── package.json                   # Root package.json (workspaces)
│   ├── pnpm-workspace.yaml           # or npm/yarn workspaces
│   ├── turbo.json                     # Turborepo config (optional)
│   └── README.md
│
├── modules/
│   ├── InvestorManagement/
│   │   └── services/                  # 8 backend services
│   ├── PortfolioManagement/           # Other modules
│   ├── NAVCalculation/
│   └── ...
│
└── nextapp/                           # Existing Next.js app (to be migrated)
```

## Key Components

### 1. Shared UI Package (Module Federation Host)

**Location**: `frontends/packages/shared-ui/`

**Purpose**: Expose shared components, hooks, and utilities that all frontends can consume

**Exposed Modules**:

- Layout components (Header, Footer, Sidebar, MainLayout)
- Common UI components (Button, Input, Modal, Table, etc.)
- Authentication components (AuthGuard, PermissionGuard)
- Theme provider and context
- Shared hooks (useAuth, useTheme, usePermissions)
- HTTP client utilities
- Error boundary components

**Module Federation Config**:

```typescript
// next.config.ts
const NextFederationPlugin = require('@module-federation/nextjs-mf');

module.exports = {
  webpack: (config, options) => {
    config.plugins.push(
      new NextFederationPlugin({
        name: 'shared_ui',
        filename: 'static/chunks/remoteEntry.js',
        exposes: {
          './Header': './src/components/layout/Header',
          './Footer': './src/components/layout/Footer',
          './MainLayout': './src/components/layout/MainLayout',
          './Button': './src/components/ui/Button',
          './useAuth': './src/hooks/useAuth',
          './ThemeProvider': './src/providers/ThemeProvider',
        },
        shared: {
          react: { singleton: true, requiredVersion: '^19.0.0' },
          'react-dom': { singleton: true, requiredVersion: '^19.0.0' },
        },
      })
    );
    return config;
  },
};
```

### 2. Module Frontends

**Structure**: Each module frontend is a complete Next.js application that integrates with multiple backend services

**Key Features**:

- Independent routing (Next.js App Router)
- Module-specific components and pages organized by service
- Direct API integration with all backend services in that module
- Module Federation remote configuration to consume shared UI
- Independent build and deployment

**Example: Investor Management Frontend**

This frontend integrates with all 8 Investor Management services:

```typescript
// frontends/apps/investor-management-frontend/next.config.ts
const NextFederationPlugin = require('@module-federation/nextjs-mf');

module.exports = {
  webpack: (config, options) => {
    config.plugins.push(
      new NextFederationPlugin({
        name: 'investor_management_frontend',
        remotes: {
          shared_ui: 'shared_ui@http://localhost:3000/_next/static/chunks/remoteEntry.js',
        },
        shared: {
          react: { singleton: true },
          'react-dom': { singleton: true },
        },
      })
    );
    return config;
  },
};
```

**Route Structure**:
```
/investor-management/
├── /identity              → IdentityService pages
├── /investor-profile     → InvestorProfileService pages
├── /ekyc                 → EkycService pages
├── /compliance           → ComplianceService pages
├── /audit                → AuditService pages
├── /fund-balance         → FundBalanceService pages
├── /payment              → PaymentService pages
└── /notification         → NotificationService pages
```

**Usage in Components**:

```typescript
// frontends/apps/investor-management-frontend/src/app/identity/page.tsx
import dynamic from 'next/dynamic';
import { IdentityServiceClient } from '@api-client/investor-management/identity';

const Header = dynamic(() => import('shared_ui/Header'), { ssr: false });
const MainLayout = dynamic(() => import('shared_ui/MainLayout'), { ssr: false });

export default function IdentityPage() {
  return (
    <MainLayout>
      <Header />
      {/* Identity service pages */}
    </MainLayout>
  );
}
```

### 3. Design System Package

**Location**: `frontends/packages/design-system/`

**Purpose**: Centralized design tokens and theme configuration

**Contents**:

- Color palette
- Typography scale
- Spacing system
- Component tokens
- Theme configuration (light/dark mode)

**Usage**: Imported by all frontends to ensure consistency

### 4. API Client Package

**Location**: `frontends/packages/api-client/`

**Purpose**: Type-safe API clients for each backend service

**Structure**:

- One client per service
- Generated types from OpenAPI/Swagger
- Shared authentication handling
- Error handling utilities

## Dependency Management Strategy

### Shared Dependencies (Singleton Pattern)

**Critical**: These must be shared across all frontends to avoid conflicts:

```json
{
  "react": "^19.2.3",
  "react-dom": "^19.2.3",
  "next": "^16.1.1",
  "next-auth": "^4.24.13",
  "@tanstack/react-query": "^5.90.16"
}
```

**Configuration**: Use Module Federation's `shared` configuration to enforce singleton pattern

### Module-Specific Dependencies

Each module frontend can have its own dependencies for module-specific needs:

- Chart libraries (for Portfolio and NAV frontends)
- Form libraries (for Investor Management frontend)
- Document viewers (for Investor Management eKYC pages)
- AI/ML visualization libraries (for AI Intelligence frontend)

## Routing Strategy: Subdomains

### Subdomain Mapping

```
investor.smartfund.com          → Investor Management module frontend
portfolio.smartfund.com          → Portfolio & Transaction Management module frontend
nav.smartfund.com               → NAV Calculation & Accounting module frontend
ai.smartfund.com                → AI Intelligence module frontend
admin.smartfund.com             → Administration & Compliance module frontend
app.smartfund.com               → Shell application (optional - main entry point)
```

### Implementation

**Development**:

- Use `localhost` with different ports:
  - `localhost:3001` - Investor Management frontend
  - `localhost:3002` - Portfolio Management frontend
  - `localhost:3003` - NAV Calculation frontend
  - `localhost:3004` - AI Intelligence frontend
  - `localhost:3005` - Administration frontend
  - `localhost:3000` - Shell app (optional)

**Production**:

- Configure DNS records for each subdomain
- Use reverse proxy (Nginx/Traefik) or API Gateway to route requests
- Each frontend deployed independently
- **CDN Integration**: Each subdomain can be served via CDN for optimal performance

### Cross-Module Navigation

**Option 1: Direct Links**

```typescript
// Navigate to portfolio from investor management
<a href="https://portfolio.smartfund.com">View Portfolio</a>
```

**Option 2: Shared Navigation Component**

```typescript
// In shared-ui package
export function ModuleNavigation() {
  return (
    <nav>
      <Link href="https://investor.smartfund.com">Investor Management</Link>
      <Link href="https://portfolio.smartfund.com">Portfolio</Link>
      <Link href="https://nav.smartfund.com">NAV Calculation</Link>
      <Link href="https://ai.smartfund.com">AI Intelligence</Link>
      <Link href="https://admin.smartfund.com">Administration</Link>
    </nav>
  );
}
```

### Intra-Module Navigation (Within Investor Management)

Within the Investor Management frontend, use Next.js routing:

```typescript
// Navigate between services within the same module
<Link href="/investor-management/investor-profile">View Profile</Link>
<Link href="/investor-management/ekyc">eKYC Status</Link>
<Link href="/investor-management/fund-balance">Fund Balance</Link>
```

## CDN Integration Strategy

### Overview

**Yes, this architecture fully supports CDN usage with subdomains!** Each module frontend can be deployed behind a CDN for optimal global performance.

### CDN Architecture

```
User Request
    ↓
CDN Edge (Cloudflare/AWS CloudFront/Vercel Edge)
    ↓
Subdomain Routing (investor.smartfund.com, portfolio.smartfund.com, etc.)
    ↓
Next.js Application (SSR/SSG/ISR)
    ↓
Backend APIs
```

### CDN Configuration per Subdomain

Each subdomain can have its own CDN configuration:

```
investor.smartfund.com     → CDN → Investor Management Frontend
portfolio.smartfund.com    → CDN → Portfolio Management Frontend
nav.smartfund.com          → CDN → NAV Calculation Frontend
ai.smartfund.com           → CDN → AI Intelligence Frontend
admin.smartfund.com        → CDN → Administration Frontend
```

### Next.js Output Modes for CDN

**Option 1: Static Site Generation (SSG)** - Best for CDN

```typescript
// next.config.ts
export default {
  output: 'export', // Static export
  // All pages pre-rendered at build time
  // Perfect for CDN caching
}
```

**Option 2: Incremental Static Regeneration (ISR)** - Hybrid

```typescript
// pages/[...].tsx or app/[...]/page.tsx
export const revalidate = 3600; // Revalidate every hour
// Pages statically generated but can be updated
// CDN caches static pages, updates on revalidation
```

**Option 3: Server-Side Rendering (SSR) with Edge Runtime**

```typescript
// app/page.tsx
export const runtime = 'edge'; // Run on CDN edge
// Dynamic rendering at edge locations
// Lower latency for global users
```

**Option 4: Hybrid Approach** (Recommended)

- Static pages (landing, docs) → SSG → Full CDN caching
- Dynamic pages (dashboards, forms) → SSR/ISR → Edge rendering
- API routes → Edge functions → Low latency

### CDN Caching Strategy

**Static Assets** (JS, CSS, Images):

```typescript
// next.config.ts
export default {
  assetPrefix: 'https://cdn.smartfund.com', // CDN URL for assets
  // Or use relative paths and let CDN handle it
}
```

**Cache Headers Configuration**:

```typescript
// next.config.ts
export default {
  async headers() {
    return [
      {
        source: '/_next/static/:path*',
        headers: [
          {
            key: 'Cache-Control',
            value: 'public, max-age=31536000, immutable', // 1 year
          },
        ],
      },
      {
        source: '/images/:path*',
        headers: [
          {
            key: 'Cache-Control',
            value: 'public, max-age=86400', // 1 day
          },
        ],
      },
    ];
  },
}
```

### Module Federation and CDN

**Shared UI Package on CDN**:

```typescript
// shared-ui/next.config.ts
export default {
  output: 'export', // Static export
  assetPrefix: 'https://cdn.smartfund.com/shared-ui',
}

// Module frontends consume from CDN
// investor-frontend/next.config.ts
const NextFederationPlugin = require('@module-federation/nextjs-mf');

module.exports = {
  webpack: (config) => {
    config.plugins.push(
      new NextFederationPlugin({
        name: 'investor_management_frontend',
        remotes: {
          shared_ui: 'shared_ui@https://cdn.smartfund.com/shared-ui/_next/static/chunks/remoteEntry.js',
        },
      })
    );
    return config;
  },
};
```

### CDN Provider Options

**Option 1: Cloudflare** (Recommended for subdomains)

- Free SSL certificates
- Easy subdomain management
- Edge Workers for serverless functions
- Automatic caching
- DDoS protection

**Configuration**:

```bash
# DNS Records
investor.smartfund.com    CNAME  → investor-frontend.vercel.app
portfolio.smartfund.com   CNAME  → portfolio-frontend.vercel.app

# Cloudflare Settings
- SSL/TLS: Full (strict)
- Caching Level: Standard
- Browser Cache TTL: Respect Existing Headers
```

**Option 2: AWS CloudFront**

- Global edge locations
- Custom SSL certificates
- Integration with S3/Origin
- Lambda@Edge for edge functions

**Option 3: Vercel Edge Network**

- Built-in CDN
- Automatic subdomain support
- Edge Functions
- Zero-config deployment

**Option 4: Azure CDN / Google Cloud CDN**

- Enterprise-grade
- Integration with cloud services
- Custom rules and policies

### Deployment Architecture with CDN

```
┌─────────────────────────────────────────────────────────┐
│                    CDN Layer (Edge)                      │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │
│  │  investor.   │  │  portfolio.  │  │  nav.         │  │
│  │  smartfund   │  │  smartfund   │  │  smartfund   │  │
│  └──────┬───────┘  └──────┬───────┘  └──────┬───────┘  │
└─────────┼──────────────────┼──────────────────┼──────────┘
          │                  │                  │
          ▼                  ▼                  ▼
┌─────────────────────────────────────────────────────────┐
│              Next.js Applications (Origin)               │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │
│  │  Investor    │  │  Portfolio  │  │  NAV         │  │
│  │  Frontend    │  │  Frontend    │  │  Frontend    │  │
│  └──────┬───────┘  └──────┬───────┘  └──────┬───────┘  │
└─────────┼──────────────────┼──────────────────┼──────────┘
          │                  │                  │
          ▼                  ▼                  ▼
┌─────────────────────────────────────────────────────────┐
│                    Backend APIs                          │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │
│  │  Investor    │  │  Portfolio   │  │  NAV         │  │
│  │  Services    │  │  Services    │  │  Services    │  │
│  └──────────────┘  └──────────────┘  └──────────────┘  │
└─────────────────────────────────────────────────────────┘
```

### CDN Benefits with This Architecture

1. **Global Performance**: Users access nearest CDN edge location
2. **Reduced Latency**: Static assets cached at edge
3. **Bandwidth Savings**: CDN handles most traffic
4. **DDoS Protection**: Built-in protection from CDN providers
5. **SSL/TLS**: Free certificates for all subdomains
6. **Independent Scaling**: Each subdomain scales independently
7. **Cost Efficiency**: Pay only for what you use

### CDN Caching Rules

**Static Assets** (Build output):

- Cache: 1 year (immutable)
- Path: `/_next/static/*`

**Images**:

- Cache: 1 day - 1 week
- Path: `/images/*`, `/public/*`

**API Routes** (if using Edge Functions):

- Cache: No cache (always fresh)
- Path: `/api/*`

**HTML Pages**:

- SSG: Cache forever (until rebuild)
- ISR: Cache for revalidate period
- SSR: No cache (always fresh)

### Environment-Specific CDN Configuration

**Development**:

```typescript
// No CDN, direct localhost access
NEXT_PUBLIC_CDN_URL=
```

**Staging**:

```typescript
// Staging CDN
NEXT_PUBLIC_CDN_URL=https://staging-cdn.smartfund.com
```

**Production**:

```typescript
// Production CDN
NEXT_PUBLIC_CDN_URL=https://cdn.smartfund.com
```

### Module Federation Remote URLs with CDN

```typescript
// Development
remotes: {
  shared_ui: 'shared_ui@http://localhost:3000/_next/static/chunks/remoteEntry.js',
}

// Production
remotes: {
  shared_ui: 'shared_ui@https://cdn.smartfund.com/shared-ui/_next/static/chunks/remoteEntry.js',
}
```

### CDN Deployment Workflow

1. **Build**: Each module frontend builds independently
2. **Deploy**: Deploy to origin (Vercel/AWS/Cloudflare Pages)
3. **CDN**: CDN automatically caches from origin
4. **DNS**: Point subdomain to CDN endpoint
5. **SSL**: CDN provider issues SSL certificate

### Example: Cloudflare + Vercel Setup

```bash
# 1. Deploy to Vercel
vercel deploy --prod

# 2. Get Vercel URL
# investor-frontend.vercel.app

# 3. Configure Cloudflare DNS
# investor.smartfund.com → CNAME → investor-frontend.vercel.app

# 4. Cloudflare automatically:
# - Issues SSL certificate
# - Caches static assets
# - Provides DDoS protection
# - Routes through edge network
```

### Performance Optimization

**CDN + Next.js Optimizations**:

- Image optimization (Next.js Image component → CDN)
- Font optimization (self-hosted fonts → CDN)
- Code splitting (automatic with Next.js)
- Prefetching (Next.js Link prefetch → CDN cache)
- Compression (Gzip/Brotli at CDN edge)

### Monitoring CDN Performance

- **CDN Analytics**: Track cache hit rates, bandwidth usage
- **Real User Monitoring (RUM)**: Measure actual user experience
- **Edge Logs**: Monitor edge function execution
- **Cache Invalidation**: Tools to purge CDN cache when needed

### Cache Invalidation Strategy

```typescript
// Purge CDN cache on deployment
// Using Cloudflare API
const purgeCache = async (urls: string[]) => {
  await fetch('https://api.cloudflare.com/client/v4/zones/{zone_id}/purge_cache', {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${CF_API_TOKEN}`,
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ files: urls }),
  });
};

// On deployment
await purgeCache([
  'https://investor.smartfund.com/*',
  'https://cdn.smartfund.com/shared-ui/*',
]);
```

## State Management Strategy

### Authentication State

**Shared via Module Federation**:

- Auth context/provider in `shared-ui`
- JWT token stored in httpOnly cookies (shared across subdomains)
- All frontends consume the same auth state

### Module-Specific State

**Local State Management**:

- React Query for server state (each module frontend manages its own)
- React Context for UI state (module-specific)
- No global state sharing between modules (maintains independence)

### Cross-Service Communication

**Via Backend APIs**: Services communicate through backend APIs, not frontend state

## Build and Deployment

### Monorepo Build Tools

**Option 1: Turborepo** (Recommended)

```json
// turbo.json
{
  "pipeline": {
    "build": {
      "dependsOn": ["^build"],
      "outputs": [".next/**"]
    },
    "dev": {
      "cache": false
    }
  }
}
```

**Option 2: Nx**

- More features but heavier
- Good for large teams

**Option 3: Simple npm/pnpm workspaces**

- Lightweight
- Manual dependency management

### Independent Deployment

Each frontend can be deployed separately:

```bash
# Build investor management frontend
cd apps/investor-management-frontend
npm run build
# Deploy to investor.smartfund.com

# Build portfolio frontend
cd apps/portfolio-frontend
npm run build
# Deploy to portfolio.smartfund.com
```

### CI/CD Pipeline

Each frontend has its own pipeline:

1. Build frontend
2. Run tests
3. Build Docker image (optional)
4. Deploy to subdomain

## Conflict Avoidance Strategies

### 1. Dependency Conflicts

**Solution**: Module Federation shared dependencies

- Enforce singleton pattern for React, Next.js, etc.
- Use exact versions in shared dependencies

### 2. Routing Conflicts

**Solution**: Subdomain-based routing

- Each frontend has its own domain
- No path conflicts
- Clear service boundaries

### 3. State Conflicts

**Solution**: Isolated state management

- Each frontend manages its own state
- Only authentication shared via cookies
- No global state sharing

### 4. Style Conflicts

**Solution**: Scoped CSS and design system

- Tailwind CSS with scoped classes
- CSS Modules for component styles
- Shared design tokens from design-system package

### 5. Build Conflicts

**Solution**: Independent build processes

- Each frontend builds separately
- Turborepo handles dependency order
- Parallel builds where possible

### 6. Port Conflicts (Development)

**Solution**: Port assignment strategy

```json
// package.json scripts
{
  "dev:investor": "next dev -p 3001",
  "dev:portfolio": "next dev -p 3002",
  "dev:nav": "next dev -p 3003",
  "dev:ai": "next dev -p 3004",
  "dev:admin": "next dev -p 3005",
  "dev:shell": "next dev -p 3000"
}
```

## Development Workflow

### Setup

```bash
# Install dependencies
pnpm install

# Start all frontends in development
pnpm dev:all

# Or start specific frontend
pnpm --filter investor-management-frontend dev
```

### Adding New Module Frontend

1. Create new Next.js app in `apps/`
2. Configure Module Federation to consume `shared-ui`
3. Set up module-specific API clients for all services in that module
4. Configure subdomain routing
5. Add to workspace configuration
6. Create route structure for all services within the module

### Shared Component Updates

1. Update component in `packages/shared-ui`
2. Rebuild shared-ui package
3. All consuming frontends automatically get updates (hot reload in dev)

## Testing Strategy

### Unit Tests

- Each frontend has its own test suite
- Shared components tested in `shared-ui` package

### Integration Tests

- Test each frontend independently
- Test cross-service navigation
- Test Module Federation integration

### E2E Tests

- Test complete user flows across services
- Use Playwright or Cypress
- Test subdomain navigation

## Migration from Current Next.js App

### Phase 1: Extract Shared Components

1. Move shared components from `nextapp/` to `packages/shared-ui/`
2. Set up Module Federation in shared-ui
3. Update current app to use Module Federation

### Phase 2: Create Investor Management Frontend

1. Create investor-management-frontend Next.js app
2. Set up routes for all 8 services within the module
3. Migrate service-specific pages from nextapp/
4. Test Module Federation integration
5. Test integration with all 8 backend services

### Phase 3: Create Other Module Frontends

1. Create frontends for remaining modules (Portfolio, NAV, AI, Admin)
2. Migrate module-specific functionality
3. Update cross-module navigation

### Phase 4: Cleanup

1. Remove old `nextapp/` directory
2. Update documentation
3. Update CI/CD pipelines

## Benefits of This Architecture

1. **Independent Development**: Teams can work on different modules without conflicts
2. **Independent Deployment**: Deploy modules separately without affecting others
3. **Code Reuse**: Shared components via Module Federation
4. **Scalability**: Easy to add new module frontends
5. **Technology Flexibility**: Can use different Next.js versions per module (if needed)
6. **Clear Boundaries**: Subdomain routing creates clear module boundaries
7. **Performance**: Only load code needed for each module
8. **Logical Grouping**: Services within a module are naturally grouped together in the frontend
9. **Simpler Architecture**: One frontend per module is easier to manage than one per service
10. **CDN Support**: Full CDN integration with subdomain routing for optimal global performance

## Challenges and Mitigations

### Challenge 1: Module Federation Complexity

**Mitigation**:

- Start simple, add complexity gradually
- Document Module Federation setup clearly
- Use established patterns

### Challenge 2: Shared Dependency Updates

**Mitigation**:

- Use exact versions for shared dependencies
- Test updates in shared-ui first
- Coordinate updates across teams

### Challenge 3: Cross-Service User Experience

**Mitigation**:

- Consistent design system
- Shared navigation component
- Clear service boundaries in UI

## Next Steps

1. Set up monorepo structure with workspaces at root level
2. Create `shared-ui` package with Module Federation
3. Create `investor-management-frontend` as first module frontend
4. Migrate shared components from existing `nextapp/`
5. Set up routes for all 8 Investor Management services within the frontend
6. Create frontends for other modules (Portfolio, NAV, AI, Admin)
7. Set up subdomain routing (development and production)
8. Configure CI/CD pipelines for each module frontend
9. Set up CDN configuration for each subdomain
10. Document development workflow

## References

- [Module Federation for Next.js](https://module-federation.io/)
- [Turborepo Documentation](https://turbo.build/repo/docs)
- [Next.js App Router](https://nextjs.org/docs/app)
- [Micro-Frontend Architecture Patterns](https://martinfowler.com/articles/micro-frontends.html)
